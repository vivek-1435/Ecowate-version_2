#!/usr/bin/env bash
set -euo pipefail

TARGET_URL="${1:-http://web:8080/health/nagios}"

RESPONSE=$(curl -sS --max-time 5 -w "\n%{http_code}" "$TARGET_URL" || true)
HTTP_CODE=$(echo "$RESPONSE" | tail -n1)
BODY=$(echo "$RESPONSE" | sed '$d')

if [[ "$HTTP_CODE" != "200" ]]; then
    echo "CRITICAL - FoodBridge health endpoint returned HTTP $HTTP_CODE ($BODY)"
    exit 2
fi

if echo "$BODY" | grep -q '"status":"OK"'; then
    echo "OK - FoodBridge MVC & PostgreSQL/PostGIS healthy | $BODY"
    exit 0
else
    echo "WARNING - Unexpected health payload: $BODY"
    exit 1
fi
