D=$(mktemp -d); SRV=$(cd "$(dirname "$0")/../Server~" && pwd); cd "$(dirname "$0")"
echo '{"port":18099,"database":"'$D'/b.db","origins":["https://g.test"],"games":{"demo":{"botToken":"env:TOK","providerToken":"W","products":{"c":{"title":"C","price":500}}}},"backups":"'$D'/bk"}' > $D/c.json
TOK=1:x node --import ./stub.mjs "$SRV/src/main.mjs" $D/c.json > $D/log 2>&1 & PID=$!
sleep 1
INIT=$(node -e 'const c=require("crypto");const f={auth_date:String(Math.floor(Date.now()/1000)),user:JSON.stringify({id:7,first_name:"علی"})};const t=Object.keys(f).sort().map(k=>k+"="+f[k]).join("\n");const k=c.createHmac("sha256","WebAppData").update("1:x").digest();console.log(new URLSearchParams({...f,hash:c.createHmac("sha256",k).update(t).digest("hex")}).toString())')
R() { curl -s -m 5 -w ' %{http_code}\n' -H "x-bale-init-data: $INIT" -H 'origin: https://g.test' "$@"; }
U=http://127.0.0.1:18099/v1/demo
R $U/products; R -X POST -d '{"sku":"c"}' $U/invoice; sleep 1; R $U/purchases
R -X PUT -d '{"revision":0,"data":"سلام"}' $U/save; R $U/save; R -X POST -d 'bad' $U/score; curl -s -w ' %{http_code}\n' $U/save
head -c 1200000 /dev/zero | curl -s -o /dev/null -w 'big %{http_code}\n' -X PUT --data-binary @- $U/save
kill $PID; grep -v getUpdates $D/log
