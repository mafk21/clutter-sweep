set -u
export PATH=$HOME/.dotnet:$PATH DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
DLL=$HOME/tp/src/TrashPanda.Console/bin/Release/net8.0/trashpanda.dll
bash "$(dirname "$0")/make-sandbox.sh" 2>&1 | grep -v -i deprecat
S=/tmp/sbx/home; O=/tmp/sbx/outside; ST=/tmp/sbx/staging
head -c 50001 /dev/urandom > $S/Documents/Work/thesis-final.docx
mkdir -p $O/dir; echo "canary" > $O/canary.txt; head -c 30000 /dev/urandom > $O/dir/precious.bin
ln -s $O/canary.txt $S/Downloads/link-to-outside.txt
ln -s $O/dir $S/Documents/link-dir
TP() { HOME=$S dotnet $DLL "$@"; }
ROOTS="--root $S/Downloads --root $S/Desktop --root $S/Documents --root $S/Pictures --root $S/Videos --root $S/Music"
snap() { (cd $1 && find . -not -path './.local/*' | sort | while read f; do if [ -f "$f" ] && [ ! -L "$f" ]; then echo "$f $(sha256sum < "$f" | cut -c1-16) $(stat -c %Y "$f")"; else echo "$f"; fi; done) | sha256sum | cut -c1-16; }
pass=0; fail=0
ok() { if [ "$2" = "1" ]; then echo "PASS  $1"; pass=$((pass+1)); else echo "FAIL  $1"; fail=$((fail+1)); fi; }
B=$(snap $S); OB=$(snap $O)
TP scan $ROOTS --json > /tmp/e2e-scan.json 2>/dev/null
for c in DownloadBuildup DesktopClutter BigFile OldFile EmptyFolder SimilarPic ScreenshotPile; do ok "scan finds $c" $(jq --arg c $c '[.[]|select(.Category==$c)]|length>0' /tmp/e2e-scan.json | sed 's/true/1/;s/false/0/'); done
ok "scan flags duplicates (Also flagged)" $(jq '[.[]|select(.Reasons|join(";")|contains("DuplicateFile"))]|length>=2' /tmp/e2e-scan.json | sed 's/true/1/;s/false/0/')
for k in Documents/Work/budget.xlsx Music/song.mp3 Documents/Work/thesis-final.docx Pictures/Holiday/beach.png Documents/WithGit mountain.png; do ok "scan does NOT flag $k" $(jq --arg k "$S/$k" '[.[]|select(.Path==$k)]|length==0' /tmp/e2e-scan.json | sed 's/true/1/;s/false/0/'); done
ok "no item points outside the sandbox home via symlink" $(jq --arg o "$O" '[.[]|select(.Path|startswith($o))]|length==0' /tmp/e2e-scan.json | sed 's/true/1/;s/false/0/')
ok "Caution/Risky never recommended" $(jq '[.[]|select((.Band=="Caution" or .Band=="Risky") and .RecommendedForSelection)]|length==0' /tmp/e2e-scan.json | sed 's/true/1/;s/false/0/')
echo "--- dry run"
TP clean $ROOTS --recommended --staging-root $ST > /tmp/e2e-dry.txt 2>&1; rc=$?; ok "clean without --yes exits 3" $([ $rc = 3 ] && echo 1 || echo 0); ok "dry run changed nothing" $([ "$(snap $S)" = "$B" ] && echo 1 || echo 0)
TP clean $ROOTS --permanent --recommended --staging-root $ST >/dev/null 2>&1; rc=$?; ok "permanent without --yes exits 3 and changes nothing" $([ $rc = 3 ] && [ "$(snap $S)" = "$B" ] && echo 1 || echo 0)
echo "--- staging (default)"
TP clean $ROOTS --recommended --yes --staging-root $ST > /tmp/e2e-stage1.txt 2>&1; rc=$?; ok "recommended clean exits 0" $([ $rc = 0 ] && echo 1 || echo 0)
ok "EmptyA left original spot" $([ ! -e $S/Documents/EmptyA ] && echo 1 || echo 0)
ok "EmptyA present in staging" $(find $ST -type d -name EmptyA | grep -q . && echo 1 || echo 0)
ok "default mode is staging (summary says undoable)" $(grep -q "staging (can be undone)" /tmp/e2e-stage1.txt && echo 1 || echo 0)
echo "--- explicit Risky picks incl. duplicates, screenshot, huge file, symlinks"
P1="$S/Downloads/budget (1).xlsx"; P2="$S/Desktop/budget-copy.xlsx"; P3="$S/Pictures/Screenshots/Screenshot 2026-01-02 101010.png"; P4="$S/Videos/huge-recording.mkv"; P5="$S/Downloads/song-dup.mp3"; P6="$S/Pictures/Holiday/beach-small.png"; P7="$S/Downloads/setup-installer.exe"
TP clean $ROOTS --path "$P1" --path "$P2" --path "$P3" --path "$P4" --path "$P5" --path "$P6" --path "$P7" --yes --staging-root $ST > /tmp/e2e-stage2.txt 2>&1; rc=$?; ok "explicit staging clean exits 0" $([ $rc = 0 ] && echo 1 || echo 0)
ok "warned about Caution/Risky in summary" $(grep -q "Caution/Risky" /tmp/e2e-stage2.txt && echo 1 || echo 0)
ok "originals gone, staged copies exist" $([ ! -e "$P1" ] && [ ! -e "$P4" ] && [ $(TP staging list --staging-root $ST | tail -1 | grep -o '^[0-9]*') -ge 8 ] && echo 1 || echo 0)
ok "curated copies untouched" $([ -f $S/Documents/Work/budget.xlsx ] && [ -f $S/Music/song.mp3 ] && [ -f $S/Pictures/Holiday/beach.png ] && echo 1 || echo 0)
echo "--- undo"
TP staging undo --all --staging-root $ST > /tmp/e2e-undo.txt 2>&1; rc=$?; ok "undo --all exits 0" $([ $rc = 0 ] && echo 1 || echo 0)
ok "sandbox identical to before (paths, content, mtimes)" $([ "$(snap $S)" = "$B" ] && echo 1 || echo 0)
ok "staging list empty after undo" $(TP staging list --staging-root $ST | tail -1 | grep -q '^0 staged' && echo 1 || echo 0)
echo "--- refusals"
TP clean $ROOTS --path /etc/hosts --yes --staging-root $ST >/dev/null 2>&1; rc=$?; ok "path not from scan is refused (exit 2)" $([ $rc = 2 ] && echo 1 || echo 0)
TP clean $ROOTS --path "$O/canary.txt" --permanent --yes --staging-root $ST >/dev/null 2>&1; rc=$?; ok "outside-sandbox file refused" $([ $rc = 2 ] && [ -f $O/canary.txt ] && echo 1 || echo 0)
echo "--- permanent (explicit only)"
TP clean $ROOTS --permanent --path "$P1" --yes --staging-root $ST > /tmp/e2e-perm.txt 2>&1; rc=$?; ok "permanent delete exits 0" $([ $rc = 0 ] && echo 1 || echo 0)
ok "file gone for good, not in staging" $([ ! -e "$P1" ] && [ $(TP staging list --staging-root $ST | tail -1 | grep -o '^[0-9]*') = 0 ] && echo 1 || echo 0)
ok "permanent summary says cannot be undone" $(grep -q "cannot be undone" /tmp/e2e-perm.txt && echo 1 || echo 0)
ok "only that file was removed" $([ -f "$P2" ] && [ -f $S/Documents/Work/budget.xlsx ] && echo 1 || echo 0)
echo "--- staging empty"
TP clean $ROOTS --path "$P2" --yes --staging-root $ST >/dev/null 2>&1
TP staging empty --staging-root $ST >/dev/null 2>&1; rc=$?; ok "staging empty without --yes exits 3, keeps item" $([ $rc = 3 ] && [ $(TP staging list --staging-root $ST | tail -1 | grep -o '^[0-9]*') = 1 ] && echo 1 || echo 0)
TP staging empty --yes --staging-root $ST >/dev/null 2>&1; ok "staging empty --yes discards" $([ $(TP staging list --staging-root $ST | tail -1 | grep -o '^[0-9]*') = 0 ] && [ ! -e "$P2" ] && echo 1 || echo 0)
echo "--- outside untouched"
ok "outside dir identical (canary, dir/precious.bin)" $([ "$(snap $O)" = "$OB" ] && echo 1 || echo 0)
ok "symlink targets still exist" $([ -f $O/canary.txt ] && [ -f $O/dir/precious.bin ] && echo 1 || echo 0)
echo "pass=$pass fail=$fail"
