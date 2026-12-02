# Import TacticalTool accounts and access groups

These scripts migrate accounts and access groups from the legacy PostgreSQL schema
(`app.trollaccounts`, `app.policies`, and `app.trollpolicies`) into TrollIt.

## Run the migration in Docker

Build the image from the TrollIt repository root:

```sh
docker build \
  --file database/migrations/tacticaltool/Dockerfile \
  --tag trollit-tacticaltool-migration .
```

Before running the container, apply the current SQL Server procedures
`002-users-create.sql`, `018-troll-profiles-refresh.sql`, `033-users-update-password.sql`, and
`035-users-import.sql` to the intended TrollIt database. Existing Aspire
databases do not automatically receive updated creation scripts. Deploy the
matching current TrollIt API before running the new importer: older versions of
the API and procedure `035` overwrite existing account credentials.

Set a randomly generated secret of at least 32 characters as
`Migration__Secret` in the TrollIt API environment and restart the API. The
migration endpoint is disabled when the secret is not configured. Supply the
same value as `TROLLIT_MIGRATION_KEY`, along with the PostgreSQL connection
string and the public HTTPS base URL of the TrollIt API. Export
`TROLLIT_MIGRATION_KEY` in the shell or provide it through your deployment
platform's secret facility before running this command:

```sh
docker run --rm \
  --env TACTICALTOOL_DATABASE_URL='postgresql://user:password@postgres-host:5432/tacticaltool' \
  --env TROLLIT_API_URL='https://trollit.example/' \
  --env TROLLIT_MIGRATION_KEY \
  trollit-tacticaltool-migration
```

For an API server that uses a private or self-signed certificate, mount its
trusted CA certificate into the container and set `TROLLIT_CA_CERT_FILE`:

```sh
docker run --rm \
  --env TACTICALTOOL_DATABASE_URL='postgresql://…' \
  --env TROLLIT_API_URL='https://trollit.example/' \
  --env TROLLIT_MIGRATION_KEY \
  --env TROLLIT_CA_CERT_FILE='/certs/trollit-ca.pem' \
  --volume '/secure/path/trollit-ca.pem:/certs/trollit-ca.pem:ro' \
  trollit-tacticaltool-migration
```

The certificate must be in PEM format. TLS verification remains enabled: the
certificate presented by the API must chain to the supplied CA and its hostname
must match `TROLLIT_API_URL`. For example, a certificate issued only for
`localhost` will not validate when the URL uses `host.docker.internal`; use a
certificate containing that hostname or an API hostname covered by the certificate.

The image includes Python 3 and the PostgreSQL client. On startup it exports the
legacy data to a temporary file with restrictive permissions, runs the importer,
and removes the file when it exits. No export file is written to the host. For a
preflight check without creating accounts, add `--dry-run` to the `docker run`
command.

The connection strings contain secrets. Do not put real values in shell history,
committed files, or deployment logs; provide them through your deployment platform's
secret/environment-variable facility. Ensure the container can reach both databases
and that TrollIt's API URL resolves from inside the container.
Remove `Migration__Secret` from the API configuration and restart it immediately
after migration. Anyone holding this secret can authenticate as any migrated user.

## Export

Run the export from a machine that can connect to the legacy PostgreSQL database:

```sh
export TACTICALTOOL_DATABASE_URL='postgresql://…'
./database/migrations/tacticaltool/export.sh /secure/path/tacticaltool-export.json
```

The export contains troll numbers and restricted MountyHall passwords in **clear
text**. Protect and securely transfer the JSON file; do not commit it. The script
creates it with file permissions `0600`. Only active policy members are exported,
so pending invitations (`app.trollpolicies.active = false`) are excluded.

## Validate and import

The destination TrollIt API must be reachable over HTTPS and connected to the
intended TrollIt database. Accounts with matching troll numbers are reused without
validating or changing either password or their existing profile. Their IDs and
group memberships remain unchanged. Existing groups are not modified: each import creates new groups,
so repeated runs can create duplicates. Review partial imports before retrying.

```sh
python3 database/migrations/tacticaltool/import.py \
  /secure/path/tacticaltool-export.json \
  --dry-run

python3 database/migrations/tacticaltool/import.py \
  /secure/path/tacticaltool-export.json \
  --api-url https://trollit.example/
```

The importer creates accounts through the secret-protected `POST /api/auth/migration`.
TrollIt fetches each current MountyHall profile and stores the restricted password
using its own data-protection keys. It does not call `SP_Mouche.php` while
creating migrated accounts; flies remain unfetched until a subsequent refresh.
If the restricted password is invalid, the
account is still created and added to its groups; the user must generate a new
restricted code and reset their TrollIt password. Their profile is fetched during
that reset if it is missing; an existing profile is preserved. Other MountyHall
errors still stop the import.
For each new account, the importer assigns a fresh random temporary TrollIt password
that is never written to disk or printed. Those users must set their own TrollIt
password through the password-reset page using their restricted MountyHall password.
Existing users keep their current TrollIt password.

Each group must have at least one active legacy `owner`. The numerically smallest
owner troll number is selected as the TrollIt group owner; additional legacy owners
are imported as members. Legacy `refresh` and `readonly` memberships are also
imported as members, as requested. TrollIt does not currently retain the distinction
between those two member permissions. Imported memberships include only active
members; invitation codes are created temporarily during import and revoked after
the members join.

The API import is not transactional across all accounts and groups. If an API
request fails partway through, stop and inspect the destination before retrying;
accounts and groups already created are not automatically rolled back. Delete the
export JSON securely after verifying the migration.
