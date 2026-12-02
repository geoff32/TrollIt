#!/usr/bin/env bash
set -euo pipefail

if [[ -z "${TACTICALTOOL_DATABASE_URL:-}" ]]; then
    printf 'Set TACTICALTOOL_DATABASE_URL to the legacy PostgreSQL connection string.\n' >&2
    exit 2
fi

output_file="${1:-tacticaltool-export.json}"
script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
umask 077
temporary_file="$(mktemp "${output_file}.tmp.XXXXXX")"
trap 'rm -f -- "$temporary_file"' EXIT

psql "$TACTICALTOOL_DATABASE_URL" \
    -X -qAt -v ON_ERROR_STOP=1 \
    --file "$script_dir/export.sql" > "$temporary_file"

chmod 600 "$temporary_file"
mv -- "$temporary_file" "$output_file"
trap - EXIT

printf 'Export written to %s (permissions: 600).\n' "$output_file"
