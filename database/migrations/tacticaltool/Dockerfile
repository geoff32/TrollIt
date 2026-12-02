FROM python:3.13-slim

ENV PYTHONDONTWRITEBYTECODE=1 \
    PYTHONUNBUFFERED=1

RUN apt-get update \
    && apt-get install --yes --no-install-recommends ca-certificates postgresql-client \
    && rm -rf /var/lib/apt/lists/* \
    && groupadd --system migration \
    && useradd --system --gid migration --home-dir /app migration

WORKDIR /app
COPY --chown=migration:migration database/migrations/tacticaltool/ /app/
RUN chmod 0555 /app/run-migration.sh /app/export.sh /app/import.py

USER migration
ENTRYPOINT ["/app/run-migration.sh"]
