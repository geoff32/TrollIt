#!/usr/bin/env python3
"""Import a TacticalTool JSON export into TrollIt through its authenticated API."""

from __future__ import annotations

import argparse
import http.cookiejar
import json
import os
import re
import secrets
import ssl
import sys
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path
from typing import Any


EXPORT_FORMAT = "tacticaltool-export-v1"
VALID_RIGHTS = {"owner", "refresh", "readonly"}
TROLL_NUMBER_PATTERN = re.compile(r"^[1-9][0-9]{0,19}$")


class MigrationError(Exception):
    pass


class ApiClient:
    def __init__(
        self,
        base_url: str,
        timeout: float,
        ca_cert_file: Path | None = None,
    ) -> None:
        self.base_url = base_url.rstrip("/") + "/"
        self.timeout = timeout
        self.cookie_jar = http.cookiejar.CookieJar()
        try:
            ssl_context = ssl.create_default_context(
                cafile=str(ca_cert_file) if ca_cert_file is not None else None
            )
        except (OSError, ssl.SSLError) as error:
            raise MigrationError(
                f"Could not load the TrollIt CA certificate file: {error}."
            ) from None
        self.opener = urllib.request.build_opener(
            urllib.request.HTTPCookieProcessor(self.cookie_jar),
            urllib.request.HTTPSHandler(context=ssl_context),
        )

    def request(
        self,
        method: str,
        path: str,
        payload: dict[str, Any] | None = None,
        *,
        expect_json: bool = True,
        migration_key: str | None = None,
    ) -> Any:
        data = None if payload is None else json.dumps(payload).encode("utf-8")
        request = urllib.request.Request(
            urllib.parse.urljoin(self.base_url, path.lstrip("/")),
            data=data,
            method=method,
            headers={
                "Accept": "application/json",
                **({"Content-Type": "application/json"} if data is not None else {}),
                **({"X-TrollIt-Migration-Key": migration_key} if migration_key else {}),
            },
        )
        try:
            with self.opener.open(request, timeout=self.timeout) as response:
                body = response.read()
        except urllib.error.HTTPError as error:
            raise MigrationError(
                f"TrollIt API {method} {path} returned HTTP {error.code}."
            ) from None
        except urllib.error.URLError as error:
            if isinstance(error.reason, ssl.SSLCertVerificationError):
                raise MigrationError(
                    "TrollIt's TLS certificate is not trusted. Mount the issuing CA "
                    "certificate in PEM format and set TROLLIT_CA_CERT_FILE to its "
                    "container path; verify that it is the CA that signed the API "
                    "certificate and that TROLLIT_API_URL uses a hostname present "
                    "in that certificate."
                ) from None
            raise MigrationError(
                f"Could not reach the TrollIt API for {method} {path}: {error.reason}."
            ) from None

        if not expect_json or not body:
            return None

        try:
            return json.loads(body)
        except json.JSONDecodeError:
            raise MigrationError(
                f"TrollIt API {method} {path} returned invalid JSON."
            ) from None


def resolve_export_path(path: Path) -> Path:
    if ".." in path.parts:
        raise MigrationError("The export file path must not contain '..' segments.")
    resolved = path.expanduser().resolve()
    if resolved.suffix != ".json" or not resolved.is_file():
        raise MigrationError("The export file must be an existing .json file.")
    return resolved


def load_export(path: Path) -> tuple[list[dict[str, str]], list[dict[str, Any]]]:
    path = resolve_export_path(path)
    try:
        with path.open(encoding="utf-8") as export_file:
            data = json.load(export_file)
    except (OSError, json.JSONDecodeError) as error:
        raise MigrationError(f"Could not read the export file: {error}.") from None

    if not isinstance(data, dict) or data.get("format") != EXPORT_FORMAT:
        raise MigrationError(f"The export must use format {EXPORT_FORMAT!r}.")

    users = data.get("users")
    groups = data.get("groups")
    if not isinstance(users, list) or not isinstance(groups, list):
        raise MigrationError("The export must contain 'users' and 'groups' arrays.")

    validated_users: list[dict[str, str]] = []
    user_numbers: set[str] = set()
    for index, user in enumerate(users):
        if not isinstance(user, dict):
            raise MigrationError(f"User entry {index + 1} is not an object.")
        troll_number = user.get("trollNumber")
        restricted_password = user.get("restrictedPassword")
        if not isinstance(troll_number, str) or not TROLL_NUMBER_PATTERN.fullmatch(troll_number):
            raise MigrationError(f"User entry {index + 1} has an invalid troll number.")
        if troll_number in user_numbers:
            raise MigrationError(f"Troll number {troll_number} occurs more than once.")
        if not isinstance(restricted_password, str) or len(restricted_password) > 128:
            raise MigrationError(f"User {troll_number} has an invalid restricted password.")
        user_numbers.add(troll_number)
        validated_users.append(
            {"trollNumber": troll_number, "restrictedPassword": restricted_password}
        )

    validated_groups: list[dict[str, Any]] = []
    group_ids: set[str] = set()
    for index, group in enumerate(groups):
        if not isinstance(group, dict):
            raise MigrationError(f"Group entry {index + 1} is not an object.")
        group_id = group.get("id")
        name = group.get("name")
        members = group.get("members")
        if not isinstance(group_id, str) or not group_id:
            raise MigrationError(f"Group entry {index + 1} has no id.")
        if group_id in group_ids:
            raise MigrationError(f"Group id {group_id} occurs more than once.")
        if not isinstance(name, str) or not 2 <= len(name.strip()) <= 64:
            raise MigrationError(f"Group {group_id} has a name outside the 2–64 character limit.")
        if not isinstance(members, list) or not members:
            raise MigrationError(f"Group {name!r} has no active members.")

        group_ids.add(group_id)
        member_numbers: set[str] = set()
        validated_members: list[dict[str, str]] = []
        for member_index, member in enumerate(members):
            if not isinstance(member, dict):
                raise MigrationError(
                    f"Member {member_index + 1} in group {name!r} is not an object."
                )
            troll_number = member.get("trollNumber")
            right = member.get("right")
            if not isinstance(troll_number, str) or not TROLL_NUMBER_PATTERN.fullmatch(troll_number):
                raise MigrationError(f"Group {name!r} contains an invalid troll number.")
            if troll_number not in user_numbers:
                raise MigrationError(
                    f"Group {name!r} refers to troll {troll_number}, which has no exported account."
                )
            if troll_number in member_numbers:
                raise MigrationError(
                    f"Group {name!r} contains troll {troll_number} more than once."
                )
            if not isinstance(right, str) or right not in VALID_RIGHTS:
                raise MigrationError(
                    f"Group {name!r} contains an unsupported permission for troll {troll_number}."
                )
            member_numbers.add(troll_number)
            validated_members.append({"trollNumber": troll_number, "right": right})

        owners = [
            member for member in validated_members if member["right"] == "owner"
        ]
        if not owners:
            raise MigrationError(f"Group {name!r} has no active owner.")
        owner = min(owners, key=lambda member: int(member["trollNumber"]))
        validated_groups.append(
            {
                "id": group_id,
                "name": name.strip(),
                "members": validated_members,
                "ownerTrollNumber": owner["trollNumber"],
                "additionalOwners": len(owners) - 1,
            }
        )

    return validated_users, validated_groups


def validate_api_url(api_url: str) -> str:
    parsed = urllib.parse.urlsplit(api_url)
    if (
        parsed.scheme != "https"
        or not parsed.netloc
        or parsed.username is not None
        or parsed.password is not None
        or parsed.query
        or parsed.fragment
    ):
        raise MigrationError(
            "Use an HTTPS TrollIt API base URL without embedded credentials, query, or fragment."
        )
    return api_url.rstrip("/") + "/"


def import_export(
    api_url: str,
    users: list[dict[str, str]],
    groups: list[dict[str, Any]],
    timeout: float,
    ca_cert_file: Path | None = None,
    migration_key: str = "",
) -> None:
    sessions: dict[str, ApiClient] = {}
    for user in users:
        troll_number = user["trollNumber"]
        client = ApiClient(api_url, timeout, ca_cert_file)
        temporary_password = secrets.token_urlsafe(32)
        result = client.request(
            "POST",
            "api/migration",
            {
                "trollNumber": troll_number,
                "restrictedPassword": user["restrictedPassword"],
                "password": temporary_password,
                "passwordConfirmation": temporary_password,
            },
            migration_key=migration_key,
        )
        if (
            not isinstance(result, dict)
            or not isinstance(result.get("accountExisting"), bool)
            or (result["accountExisting"] and result.get("profileAvailable") is not None)
            or (not result["accountExisting"] and not isinstance(result.get("profileAvailable"), bool))
        ):
            raise MigrationError(
                f"TrollIt returned an invalid migration response for troll {troll_number}."
            )
        sessions[troll_number] = client
        if result["accountExisting"]:
            print(f"Reused existing TrollIt account for troll {troll_number}.")
        else:
            print(f"Created TrollIt account for troll {troll_number}.")
        if result["profileAvailable"] is False:
            print(
                f"  Troll {troll_number}: restricted password is invalid; "
                "the owner must generate a new one and reset their TrollIt password."
            )

    for group in groups:
        owner_number = group["ownerTrollNumber"]
        owner_client = sessions[owner_number]
        created_group = owner_client.request(
            "POST", "api/groups", {"name": group["name"]}
        )
        group_id = created_group.get("id") if isinstance(created_group, dict) else None
        if not isinstance(group_id, str) or not group_id:
            raise MigrationError(
                f"TrollIt did not return an id after creating group {group['name']!r}."
            )

        other_members = [
            member
            for member in group["members"]
            if member["trollNumber"] != owner_number
        ]
        if other_members:
            invitation = owner_client.request(
                "POST", f"api/groups/{group_id}/invitations"
            )
            invite_code = invitation.get("inviteCode") if isinstance(invitation, dict) else None
            invitation_id = invitation.get("id") if isinstance(invitation, dict) else None
            if not isinstance(invite_code, str) or not invite_code:
                raise MigrationError(
                    f"TrollIt did not return an invitation for group {group['name']!r}."
                )
            if not isinstance(invitation_id, str) or not invitation_id:
                raise MigrationError(
                    f"TrollIt did not return an invitation id for group {group['name']!r}."
                )

            try:
                for member in other_members:
                    member_number = member["trollNumber"]
                    sessions[member_number].request(
                        "POST", "api/groups/join", {"inviteCode": invite_code},
                        expect_json=False,
                    )
            except MigrationError as join_error:
                try:
                    owner_client.request(
                        "DELETE",
                        f"api/groups/{group_id}/invitations/{invitation_id}",
                        expect_json=False,
                    )
                except MigrationError as revoke_error:
                    raise MigrationError(
                        f"{join_error} The temporary invitation could not be revoked: "
                        f"{revoke_error}"
                    ) from None
                raise
            else:
                owner_client.request(
                    "DELETE",
                    f"api/groups/{group_id}/invitations/{invitation_id}",
                    expect_json=False,
                )

        print(
            f"Created group {group['name']!r} with {len(group['members'])} members; "
            f"owner: {owner_number}."
        )
        if group["additionalOwners"]:
            print(
                f"  Note: {group['additionalOwners']} additional legacy owner(s) "
                "were imported as members."
            )


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("export_file", type=Path, help="JSON file produced by export.sh")
    parser.add_argument(
        "--api-url",
        default=None,
        help="HTTPS TrollIt API base URL (or set TROLLIT_API_URL)",
    )
    parser.add_argument(
        "--ca-cert-file",
        type=Path,
        default=os.environ.get("TROLLIT_CA_CERT_FILE"),
        help="optional CA certificate PEM file for validating the TrollIt API TLS certificate",
    )
    parser.add_argument("--timeout", type=float, default=30.0)
    parser.add_argument(
        "--dry-run",
        action="store_true",
        help="validate the export without making API calls",
    )
    args = parser.parse_args()

    try:
        users, groups = load_export(args.export_file)
        if args.dry_run:
            print(
                f"Export is valid: {len(users)} account(s), "
                f"{len(groups)} group(s), "
                f"{sum(len(group['members']) for group in groups)} active membership(s)."
            )
            return 0

        api_url = validate_api_url(args.api_url or os.environ.get("TROLLIT_API_URL", ""))
        if args.timeout <= 0:
            raise MigrationError("The timeout must be greater than zero.")
        if args.ca_cert_file is not None and not args.ca_cert_file.is_file():
            raise MigrationError(
                f"The TrollIt CA certificate file does not exist: {args.ca_cert_file}."
            )
        migration_key = os.environ.get("TROLLIT_MIGRATION_KEY", "")
        if len(migration_key) < 32 or not migration_key.strip():
            raise MigrationError("Set TROLLIT_MIGRATION_KEY to the migration secret (at least 32 characters).")
        import_export(api_url, users, groups, args.timeout, args.ca_cert_file, migration_key)
    except MigrationError as error:
        print(f"Import failed: {error}", file=sys.stderr)
        return 1

    print("Import complete. Users can set their TrollIt password using password reset.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
