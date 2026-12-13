#!/bin/bash
# Se ejecuta DENTRO del contenedor:
#   docker exec tiendalatam-sqlserver bash /scripts/cargar.sh
set -e
mkdir -p /tmp/csv16
for f in /csv/*.csv; do
  # quita el BOM UTF-8 y los \r (CRLF -> LF) y convierte a UTF-16LE (lo que BULK INSERT entiende en Linux)
  out="/tmp/csv16/$(basename "$f")"
  printf '\xff\xfe' > "$out"   # BOM UTF-16LE: BULK INSERT la exige para widechar
  sed -e '1s/^\xEF\xBB\xBF//' -e 's/\r$//' "$f" | iconv -f UTF-8 -t UTF-16LE >> "$out"
done
for s in /scripts/01_crear_tablas.sql /scripts/02_cargar_csv.sql; do
  echo "== $s"
  /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -i "$s"
done
