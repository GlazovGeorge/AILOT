#!/usr/bin/env bash
# Нагрузочный профиль: около 200 посетителей с паузой между запросами (обычный трафик) и
# всплеск в 200 одновременных соединений (проверка отказоустойчивости под пиком). Инструмент —
# обычный curl в фоне, без внешних зависимостей. Два режима:
#   ./profile.sh visitors <base_url> <посетителей> <секунд> <пауза_мин> <пауза_макс>
#   ./profile.sh burst    <base_url> <соединений> <секунд>
# Публичные GET-страницы только — без /checkout, /advice, /cart/lines (риск создать реальные
# заказы/письма на живом сервере); штурм лимитера — отдельным решением, не этим скриптом.
set -Eeuo pipefail

MODE="${1:?mode: visitors|burst}"
BASE="${2:?base url}"
OUT="${OUT_DIR:-$(dirname "$0")/results}"
mkdir -p "$OUT"

PATHS=(/ /category/instrumenty-i-rashodniki /category/testovye-tovary /product/tovar_1 /product/testov_tovar "/search?q=%D1%82%D0%BE%D0%B2%D0%B0%D1%80")

hit() { # hit <path> <out_file>
  # code total connect(dns+tcp+tls) server(starttransfer-appconnect) path — код процесса на
  # каждый запрос новый, connect/TLS отдельно от серверного времени, чтобы не путать одно
  # с другим при чтении результата.
  local result
  result="$(curl -s -o /dev/null -w '%{http_code} %{time_total} %{time_appconnect} %{time_starttransfer}' "$BASE$1" || echo "000 -1 -1 -1")"
  echo "$(date -u +%H:%M:%S.%3N) $result $1" >> "$2"
}

case "$MODE" in
  visitors)
    N="${3:?visitors}"; DUR="${4:?seconds}"; PMIN="${5:-3}"; PMAX="${6:-10}"
    END=$(( $(date +%s) + DUR ))
    echo "== visitors: $N, ${DUR}s, pause ${PMIN}-${PMAX}s, $BASE ==" | tee "$OUT/visitors.log"
    for ((i=1;i<=N;i++)); do
      ( f="$OUT/visitor-$i.log"; : > "$f"
        while [ "$(date +%s)" -lt "$END" ]; do
          for p in "${PATHS[@]}"; do
            [ "$(date +%s)" -lt "$END" ] || break
            hit "$p" "$f"
            sleep "$(awk -v a="$PMIN" -v b="$PMAX" 'BEGIN{srand(); print a+rand()*(b-a)}')"
          done
        done ) &
    done
    wait
    cat "$OUT"/visitor-*.log > "$OUT/visitors-all.log"
    echo "готово: $(wc -l < "$OUT/visitors-all.log") запросов" | tee -a "$OUT/visitors.log"
    ;;
  burst)
    N="${3:?connections}"; DUR="${4:?seconds}"
    END=$(( $(date +%s) + DUR ))
    echo "== burst: $N одновременных, ${DUR}s, $BASE ==" | tee "$OUT/burst.log"
    for ((i=1;i<=N;i++)); do
      ( f="$OUT/burst-$i.log"; : > "$f"
        while [ "$(date +%s)" -lt "$END" ]; do
          p="${PATHS[$((RANDOM % ${#PATHS[@]}))]}"
          hit "$p" "$f"
        done ) &
    done
    wait
    cat "$OUT"/burst-*.log > "$OUT/burst-all.log"
    echo "готово: $(wc -l < "$OUT/burst-all.log") запросов" | tee -a "$OUT/burst.log"
    ;;
  *) echo "неизвестный режим: $MODE" >&2; exit 1 ;;
esac
