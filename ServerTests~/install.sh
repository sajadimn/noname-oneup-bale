set -eu
ROOT=$(mktemp -d); SOURCE=$(cd "$(dirname "$0")/../Server~" && pwd); mkdir -p "$ROOT/bin" "$ROOT/server" "$ROOT/etc/nginx/sites-available" "$ROOT/etc/nginx/sites-enabled" "$ROOT/etc/systemd/system" "$ROOT/etc/cron.daily" "$ROOT/commands" "$ROOT/opt" "$ROOT/var/lib" "$ROOT/www"
cp -R "$SOURCE/." "$ROOT/server/"
sed -e "s#/opt/#$ROOT/opt/#; s#=/etc/#=$ROOT/etc/#; s#=/var/lib/#=$ROOT/var/lib/#; s#=/var/www/#=$ROOT/www/#; s#=/usr/local/bin#=$ROOT/commands#; s#/etc/letsencrypt#$ROOT/etc/letsencrypt#" -e 's/^\[\[ \$EUID.*$//' -e 's#< /dev/tty#< /dev/null#' "$SOURCE/setup.sh" > "$ROOT/server/setup.sh"
for name in apt-get useradd chown nginx systemctl certbot curl sleep; do printf '#!/bin/sh\necho "%s $*" >> "%s/calls"\n' $name "$ROOT" > "$ROOT/bin/$name"; done
printf '#!/bin/sh\nshift 3\nexec "$@"\n' > "$ROOT/bin/runuser"
chmod +x "$ROOT"/bin/*
ln -s "$ROOT/commands/bale-server-check" "$ROOT/bin/bale-server-check"
game() { echo "{\"database\":\"bale.db\",\"origins\":[\"https://g.test\"],\"games\":{\"$1\":{\"botToken\":\"1:x\"}}}" > "$ROOT/$1.json"; }
game first; game second
printf 'globalThis.fetch = async () => ({ status: 200, json: async () => ({ ok: true, result: { username: "bot" } }) });\n' > "$ROOT/stub.mjs"
run() { PATH="$ROOT/bin:$PATH" SUDO_USER=me NODE_OPTIONS="--import $ROOT/stub.mjs" bash "$ROOT/server/setup.sh" g.test "$1"; }
run "$ROOT/first.json" > "$ROOT/out1"
grep -q "upload to:   me@g.test:$ROOT/www/bale-games/play/first/" "$ROOT/out1"; grep -q "web address: https://g.test/play/first/" "$ROOT/out1"
SITE="$ROOT/etc/nginx/sites-available/bale-server"; grep -q "include .*snippets/bale-games.conf;" "$SITE"
sed -i.bak '/snippets/d' "$SITE"; printf 'server {\n  server_name g.test;\n  return 301 https://$host$request_uri;\n}\n' >> "$SITE"
run "$ROOT/second.json" > "$ROOT/out2"
[ "$(grep -c 'snippets/bale-games.conf' "$SITE")" = 1 ]; grep -A1 server_name "$SITE" | head -2 | grep -q include
[ -d "$ROOT/www/bale-games/play/first" ]; [ -d "$ROOT/www/bale-games/play/second" ]
grep -q 'location ~ \\.js\\.br\$ {' "$ROOT/etc/nginx/snippets/bale-games.conf"
PATH="$ROOT/bin:$PATH" "$ROOT/commands/bale-server-errors" first | grep -q "no errors"
P="$ROOT/www/bale-games/play/first"; mkdir -p "$P/Build" "$P/StreamingAssets-aaaaaaaa" "$P/StreamingAssets-bbbbbbbb"; echo '"Build/new one.data?v=1" "StreamingAssets-bbbbbbbb"' > "$P/index.html"; touch "$P/Build/new one.data" "$P/Build/old one.data"
bash "$ROOT/etc/cron.daily/bale-games-clean"; [ -f "$P/Build/old one.data" ]
sed 's/ -ctime +7//' "$ROOT/etc/cron.daily/bale-games-clean" > "$ROOT/clean-now"; bash "$ROOT/clean-now"
[ -f "$P/Build/new one.data" ]; [ ! -f "$P/Build/old one.data" ]; [ -d "$P/StreamingAssets-bbbbbbbb" ]; [ ! -d "$P/StreamingAssets-aaaaaaaa" ]
cat "$ROOT/etc/nginx/snippets/bale-games.conf" "$SITE"; echo "install: all good"
