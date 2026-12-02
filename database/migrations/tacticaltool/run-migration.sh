#!/usr/bin/env bash
set -euo pipefail

if [[ -z "${TACTICALTOOL_DATABASE_URL:-}" ]]; then
    printf 'Set TACTICALTOOL_DATABASE_URL to the legacy PostgreSQL connection string.\n' >&2
    exit 2
fi

if [[ -z "${TROLLIT_API_URL:-}" ]]; then
    printf 'Set TROLLIT_API_URL to the HTTPS base URL of the TrollIt API.\n' >&2
    exit 2
fi

if [[ "$TROLLIT_API_URL" != https://* ]]; then
    printf 'TROLLIT_API_URL must use HTTPS.\n' >&2
    exit 2
fi

if [[ -z "${TROLLIT_MIGRATION_KEY:-}" ]]; then
    printf 'Set TROLLIT_MIGRATION_KEY to the temporary TrollIt migration secret.\n' >&2
    exit 2
fi

umask 077
export_file="$(mktemp /tmp/tacticaltool-export.XXXXXX.json)"
trap 'rm -f -- "$export_file"' EXIT

/app/export.sh "$export_file"
python3 /app/import.py "$export_file" --api-url "$TROLLIT_API_URL" "$@"
