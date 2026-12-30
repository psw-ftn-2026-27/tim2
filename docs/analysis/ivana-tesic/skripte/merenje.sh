# Source this file after setting B (backend address) and L (backend log file); m <label> <token> <method> <path> prints the median of 5 calls.
# m <label> <token> <method> <path>: warm-up once, then 5 runs; median time, response size, DB commands per request
m() { local label=$1 tok=$2 meth=$3 path=$4 times=() before after
  curl -s -o /dev/null -X $meth -H "Authorization: Bearer $tok" "$B$path"
  before=$(grep -c "Executed DbCommand" $L)
  for i in 1 2 3 4 5; do times+=($(curl -s -o /dev/null -w "%{time_total}" -X $meth -H "Authorization: Bearer $tok" "$B$path")); done
  after=$(grep -c "Executed DbCommand" $L)
  size=$(curl -s -X $meth -H "Authorization: Bearer $tok" "$B$path" | wc -c)
  code=$(curl -s -o /dev/null -w "%{http_code}" -X $meth -H "Authorization: Bearer $tok" "$B$path")
  med=$(printf "%s\n" "${times[@]}" | sort -n | sed -n 3p)
  printf "%-34s %s  median %6.0f ms  %8s B  %s queries/req\n" "$label" "$code" "$(awk "BEGIN{print $med*1000}")" "$size" "$(( (after-before)/5 ))"; }
