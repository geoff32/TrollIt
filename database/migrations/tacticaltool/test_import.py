import contextlib
from http.server import BaseHTTPRequestHandler, HTTPServer
import importlib.util
import io
import json
import os
from pathlib import Path
import tempfile
import threading
import unittest
from unittest.mock import patch
from urllib.request import Request, urlopen
from urllib.parse import parse_qs, urlsplit


spec = importlib.util.spec_from_file_location("tacticaltool_import", Path(__file__).with_name("import.py"))
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


@contextlib.contextmanager
def fake_mountyhall():
    requests = []
    characteristic = {"Car": 1, "Bmp": 0, "Bmm": 0}

    class FakeMountyHall(BaseHTTPRequestHandler):
        def do_GET(self):
            url = urlsplit(self.path)
            requests.append(url.path)
            if url.path == "/SP_Mouche.php":
                self.send_response(200)
                self.end_headers()
                self.wfile.write(b"42;Test fly;Crobate;1;Present\n")
                return
            if url.path != "/SP_Profil4.php":
                self.send_response(500)
                self.end_headers()
                return
            number = int(parse_qs(url.query)["Numero"][0])
            profile = {
                "Troll": {"Id": number, "Nom": "Test Troll", "Race": "Race", "RaceNomCourt": "R", "Niveau": 1},
                "Situation": {"Fatigue": {"Car": 0, "Bm": 0}},
                "Caracs": {name: characteristic for name in (
                    "Att", "Esq", "Deg", "Reg", "PvMax", "PvActuels", "Vue", "Rm", "Mm",
                    "Arm", "Dla", "Poids", "Concentration",
                )},
                "Sorts": [], "Competences": [],
            }
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.end_headers()
            self.wfile.write(json.dumps(profile).encode())

        def log_message(self, *_args):
            pass

    server = HTTPServer(("127.0.0.1", int(os.environ["TROLLIT_TEST_MOUNTYHALL_PORT"])), FakeMountyHall)
    thread = threading.Thread(target=server.serve_forever)
    thread.start()
    try:
        yield requests
    finally:
        server.shutdown()
        thread.join()
        server.server_close()


def api_post(path, payload, migration=False):
    headers = {"Content-Type": "application/json"}
    if migration:
        headers["X-TrollIt-Migration-Key"] = os.environ["TROLLIT_TEST_MIGRATION_KEY"]
    request = Request(
        os.environ["TROLLIT_TEST_API_URL"].rstrip("/") + path,
        data=json.dumps(payload).encode(), headers=headers, method="POST",
    )
    with urlopen(request, timeout=10) as response:
        return json.load(response)


class ImportMigrationTests(unittest.TestCase):
    @unittest.skipUnless(
        os.environ.get("TROLLIT_TEST_API_URL") and os.environ.get("TROLLIT_TEST_MOUNTYHALL_PORT"),
        "isolated API and MountyHall fixtures not configured",
    )
    def test_profile_refresh_leaves_unfetched_flies_unfetched(self):
        with fake_mountyhall() as requests:
            registration = Request(
                os.environ["TROLLIT_TEST_API_URL"].rstrip("/") + "/api/auth/register",
                data=json.dumps({
                    "trollNumber": "795", "restrictedPassword": "valid",
                    "password": "temporary-password-123", "passwordConfirmation": "temporary-password-123",
                }).encode(),
                headers={"Content-Type": "application/json"},
                method="POST",
            )
            with urlopen(registration, timeout=10) as response:
                cookie = response.headers["Set-Cookie"].split(";", 1)[0]
            requests.clear()
            request = Request(
                os.environ["TROLLIT_TEST_API_URL"].rstrip("/") + "/api/trolls/profile/refresh",
                data=b"{}", headers={"Content-Type": "application/json", "Cookie": cookie},
                method="POST",
            )
            with urlopen(request, timeout=10) as response:
                refreshed = json.load(response)
            self.assertEqual(requests, ["/SP_Profil4.php"])
            self.assertEqual(refreshed["flies"], [])
            self.assertIsNone(refreshed["fliesRetrievedAt"])

    @unittest.skipUnless(
        os.environ.get("TROLLIT_TEST_API_URL") and os.environ.get("TROLLIT_TEST_MOUNTYHALL_PORT"),
        "isolated API and MountyHall fixtures not configured",
    )
    def test_profile_refresh_preserves_flies_without_calling_fly_script(self):
        with fake_mountyhall() as requests:
            registration = Request(
                os.environ["TROLLIT_TEST_API_URL"].rstrip("/") + "/api/auth/register",
                data=json.dumps({
                    "trollNumber": "794", "restrictedPassword": "valid",
                    "password": "temporary-password-123", "passwordConfirmation": "temporary-password-123",
                }).encode(),
                headers={"Content-Type": "application/json"},
                method="POST",
            )
            with urlopen(registration, timeout=10) as response:
                cookie = response.headers["Set-Cookie"].split(";", 1)[0]

            def authenticated_post(path):
                request = Request(
                    os.environ["TROLLIT_TEST_API_URL"].rstrip("/") + path,
                    data=b"{}", headers={"Content-Type": "application/json", "Cookie": cookie},
                    method="POST",
                )
                with urlopen(request, timeout=10) as response:
                    return json.load(response)

            flies = authenticated_post("/api/trolls/profile/flies/refresh")
            self.assertEqual(len(flies["flies"]), 1)
            self.assertEqual(flies["flies"][0]["id"], "42")
            get_profile = Request(
                os.environ["TROLLIT_TEST_API_URL"].rstrip("/") + "/api/trolls/profile",
                headers={"Cookie": cookie},
            )
            with urlopen(get_profile, timeout=10) as response:
                before = json.load(response)
            requests.clear()
            refreshed = authenticated_post("/api/trolls/profile/refresh")
            self.assertEqual(requests, ["/SP_Profil4.php"])
            self.assertEqual(refreshed["flies"], before["flies"])
            self.assertEqual(refreshed["fliesRetrievedAt"], before["fliesRetrievedAt"])
            self.assertIsNotNone(before["fliesRetrievedAt"])
            requests.clear()
            again = authenticated_post("/api/trolls/profile/refresh")
            self.assertEqual(requests, ["/SP_Profil4.php"])
            self.assertEqual(again["flies"], before["flies"])
            self.assertEqual(again["fliesRetrievedAt"], before["fliesRetrievedAt"])

    @unittest.skipUnless(
        os.environ.get("TROLLIT_TEST_API_URL") and os.environ.get("TROLLIT_TEST_MOUNTYHALL_PORT"),
        "isolated API and MountyHall fixtures not configured",
    )
    def test_registration_fetches_profile_without_calling_flies(self):
        with fake_mountyhall() as requests:
            result = api_post("/api/auth/register", {
                "trollNumber": "790", "restrictedPassword": "valid",
                "password": "temporary-password-123", "passwordConfirmation": "temporary-password-123",
            })
        self.assertEqual(result["trollNumber"], "790")
        self.assertEqual(requests, ["/SP_Profil4.php"])

    @unittest.skipUnless(
        os.environ.get("TROLLIT_TEST_API_URL") and os.environ.get("TROLLIT_TEST_MOUNTYHALL_PORT"),
        "isolated API and MountyHall fixtures not configured",
    )
    def test_password_reset_creates_missing_profile_without_calling_flies(self):
        with fake_mountyhall() as requests:
            imported = api_post("/api/auth/migration", {
                "trollNumber": "791", "restrictedPassword": "",
                "password": "temporary-password-123", "passwordConfirmation": "temporary-password-123",
            }, migration=True)
            self.assertFalse(imported["profileAvailable"])
            result = api_post("/api/auth/reset-password", {
                "trollNumber": "791", "restrictedPassword": "valid",
                "newPassword": "new-password-12345", "passwordConfirmation": "new-password-12345",
            })
            login = api_post("/api/auth/login", {
                "trollNumber": "791", "password": "new-password-12345",
            })
        self.assertIn("réinitialisé", result["message"])
        self.assertEqual(login["trollNumber"], "791")
        self.assertEqual(requests, ["/SP_Profil4.php"])

    @unittest.skipUnless(
        os.environ.get("TROLLIT_TEST_API_URL") and os.environ.get("TROLLIT_TEST_MOUNTYHALL_PORT"),
        "isolated API and MountyHall fixtures not configured",
    )
    def test_password_reset_with_existing_profile_does_not_call_flies(self):
        with fake_mountyhall() as requests:
            api_post("/api/auth/register", {
                "trollNumber": "792", "restrictedPassword": "valid",
                "password": "temporary-password-123", "passwordConfirmation": "temporary-password-123",
            })
            requests.clear()
            result = api_post("/api/auth/reset-password", {
                "trollNumber": "792", "restrictedPassword": "valid",
                "newPassword": "new-password-12345", "passwordConfirmation": "new-password-12345",
            })
        self.assertIn("réinitialisé", result["message"])
        self.assertEqual(requests, ["/SP_Profil4.php"])

    @unittest.skipUnless(
        os.environ.get("TROLLIT_TEST_API_URL") and os.environ.get("TROLLIT_TEST_MOUNTYHALL_PORT"),
        "isolated API and MountyHall fixtures not configured",
    )
    def test_new_account_fetches_profile_without_calling_flies(self):
        requests = []
        characteristic = {"Car": 1, "Bmp": 0, "Bmm": 0}
        profile = {
            "Troll": {"Id": 789, "Nom": "Migration Troll", "Race": "Race", "RaceNomCourt": "R", "Niveau": 1},
            "Situation": {"Fatigue": {"Car": 0, "Bm": 0}},
            "Caracs": {name: characteristic for name in (
                "Att", "Esq", "Deg", "Reg", "PvMax", "PvActuels", "Vue", "Rm", "Mm",
                "Arm", "Dla", "Poids", "Concentration",
            )},
            "Sorts": [],
            "Competences": [],
        }

        class FakeMountyHall(BaseHTTPRequestHandler):
            def do_GET(self):
                requests.append(self.path.split("?", 1)[0])
                if requests[-1] != "/SP_Profil4.php":
                    self.send_response(500)
                    self.end_headers()
                    return
                self.send_response(200)
                self.send_header("Content-Type", "application/json")
                self.end_headers()
                self.wfile.write(json.dumps(profile).encode())

            def log_message(self, *_args):
                pass

        server = HTTPServer(("127.0.0.1", int(os.environ["TROLLIT_TEST_MOUNTYHALL_PORT"])), FakeMountyHall)
        thread = threading.Thread(target=server.serve_forever)
        thread.start()
        try:
            body = json.dumps({
                "trollNumber": "789", "restrictedPassword": "valid",
                "password": "temporary-password-123", "passwordConfirmation": "temporary-password-123",
            }).encode()
            request = Request(
                os.environ["TROLLIT_TEST_API_URL"].rstrip("/") + "/api/auth/migration",
                data=body,
                headers={
                    "Content-Type": "application/json",
                    "X-TrollIt-Migration-Key": os.environ["TROLLIT_TEST_MIGRATION_KEY"],
                },
                method="POST",
            )
            with urlopen(request, timeout=10) as response:
                result = json.load(response)
            self.assertFalse(result["accountExisting"])
            self.assertTrue(result["profileAvailable"])
            self.assertEqual(requests, ["/SP_Profil4.php"])
        finally:
            server.shutdown()
            thread.join()
            server.server_close()

    @unittest.skipUnless(os.environ.get("TROLLIT_TEST_API_URL"), "isolated API fixture not configured")
    def test_existing_account_endpoint_skips_mountyhall_and_signs_in(self):
        body = json.dumps({
            "trollNumber": "123", "restrictedPassword": "must-not-be-validated",
            "password": "temporary-password-123", "passwordConfirmation": "temporary-password-123",
        }).encode()
        request = Request(
            os.environ["TROLLIT_TEST_API_URL"].rstrip("/") + "/api/auth/migration",
            data=body,
            headers={
                "Content-Type": "application/json",
                "X-TrollIt-Migration-Key": os.environ["TROLLIT_TEST_MIGRATION_KEY"],
            },
            method="POST",
        )
        with urlopen(request, timeout=10) as response:
            result = json.load(response)
            self.assertTrue(result["accountExisting"])
            self.assertIsNone(result["profileAvailable"])
            self.assertEqual(result["user"]["trollNumber"], "123")
            self.assertIn("Set-Cookie", response.headers)

    def test_empty_restricted_password_is_accepted_in_export(self):
        data = {
            "format": "tacticaltool-export-v1",
            "users": [{"trollNumber": "1", "restrictedPassword": ""}],
            "groups": [{
                "id": "legacy-id", "name": "Group",
                "members": [{"trollNumber": "1", "right": "owner"}],
            }],
        }
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "export.json"
            path.write_text(json.dumps(data), encoding="utf-8")
            users, groups = module.load_export(path)
        self.assertEqual(users[0]["restrictedPassword"], "")
        self.assertEqual(groups[0]["ownerTrollNumber"], "1")

    def test_invalid_restricted_password_account_joins_group(self):
        requests = []

        class FakeClient:
            def __init__(self, _url, _timeout, _ca_cert):
                self.troll_number = None

            def request(self, method, path, payload=None, *, expect_json=True, migration_key=None):
                if path == "api/auth/migration":
                    self.troll_number = payload["trollNumber"]
                    requests.append((self.troll_number, method, path, migration_key))
                    return {"accountExisting": False, "profileAvailable": self.troll_number != "2"}
                requests.append((self.troll_number, method, path, migration_key))
                if path == "api/groups":
                    return {"id": "group-id"}
                if path == "api/groups/group-id/invitations":
                    return {"id": "invitation-id", "inviteCode": "code"}
                return None

        users = [
            {"trollNumber": "1", "restrictedPassword": "valid"},
            {"trollNumber": "2", "restrictedPassword": "invalid"},
        ]
        groups = [{
            "name": "Group",
            "ownerTrollNumber": "2",
            "additionalOwners": 0,
            "members": [
                {"trollNumber": "1", "right": "refresh"},
                {"trollNumber": "2", "right": "owner"},
            ],
        }]
        output = io.StringIO()
        with patch.object(module, "ApiClient", FakeClient), contextlib.redirect_stdout(output):
            module.import_export("https://example.test/", users, groups, 30, None, "test-key")

        self.assertIn("Troll 2: restricted password is invalid", output.getvalue())
        self.assertIn(("2", "POST", "api/groups", None), requests)
        self.assertIn(("1", "POST", "api/groups/join", None), requests)
        self.assertIn(("2", "DELETE", "api/groups/group-id/invitations/invitation-id", None), requests)
        self.assertEqual(
            [key for _, _, path, key in requests if path == "api/auth/migration"],
            ["test-key", "test-key"],
        )
        self.assertTrue(all(key is None for _, _, path, key in requests if path != "api/auth/migration"))

    def test_existing_account_is_reused_for_group_without_invalid_password_warning(self):
        requests = []

        class FakeClient:
            def __init__(self, _url, _timeout, _ca_cert):
                self.troll_number = None

            def request(self, method, path, payload=None, *, expect_json=True, migration_key=None):
                if path == "api/auth/migration":
                    self.troll_number = payload["trollNumber"]
                    return {"accountExisting": True, "profileAvailable": None}
                requests.append((self.troll_number, method, path))
                if path == "api/groups":
                    return {"id": "group-id"}
                if path == "api/groups/group-id/invitations":
                    return {"id": "invitation-id", "inviteCode": "code"}
                return None

        users = [
            {"trollNumber": "1", "restrictedPassword": "invalid"},
            {"trollNumber": "2", "restrictedPassword": ""},
        ]
        groups = [{
            "name": "Group", "ownerTrollNumber": "1", "additionalOwners": 0,
            "members": [
                {"trollNumber": "1", "right": "owner"},
                {"trollNumber": "2", "right": "readonly"},
            ],
        }]
        output = io.StringIO()
        with patch.object(module, "ApiClient", FakeClient), contextlib.redirect_stdout(output):
            module.import_export("https://example.test/", users, groups, 30, None, "test-key")

        self.assertIn("Reused existing TrollIt account for troll 1.", output.getvalue())
        self.assertIn("Reused existing TrollIt account for troll 2.", output.getvalue())
        self.assertNotIn("restricted password is invalid", output.getvalue())
        self.assertIn(("1", "POST", "api/groups"), requests)
        self.assertIn(("2", "POST", "api/groups/join"), requests)

    def test_legacy_migration_response_is_rejected(self):
        class FakeClient:
            def __init__(self, _url, _timeout, _ca_cert):
                pass

            def request(self, *_args, **_kwargs):
                return {"profileAvailable": True}

        with patch.object(module, "ApiClient", FakeClient):
            with self.assertRaises(module.MigrationError):
                module.import_export(
                    "https://example.test/",
                    [{"trollNumber": "1", "restrictedPassword": "invalid"}],
                    [], 30, None, "test-key",
                )

    def test_invalid_migration_response_stops_before_group_creation(self):
        class FakeClient:
            def __init__(self, _url, _timeout, _ca_cert):
                pass

            def request(self, *_args, **_kwargs):
                return {}

        with patch.object(module, "ApiClient", FakeClient):
            with self.assertRaises(module.MigrationError):
                module.import_export(
                    "https://example.test/",
                    [{"trollNumber": "1", "restrictedPassword": "invalid"}],
                    [],
                    30,
                    None,
                    "test-key",
                )


if __name__ == "__main__":
    unittest.main()
