#!/bin/sh
# Builds and runs the benchmarks of docs/cpu-measurements-hu.md, about 90 seconds. Use Git Bash.
# Usage: run.sh [x64|x86] [pilot|approach|retry], all of them without a name
set -e
cd "$(dirname "$0")"
platform=${1:-x64}
commit=7e7fcb14
out=$(mktemp -d)
trap 'rm -rf "$out"' EXIT
# the measured classes come from PR #7
git cat-file -e $commit 2>/dev/null || git fetch -q https://github.com/gunicsba/AgOpenGPS pull/7/head
root=$(git rev-parse --show-toplevel)
for class in CToolPilot CToolGuide; do
  git -C "$root" show $commit:SourceCode/GPS/Classes/$class.cs > "$out/$class.cs"
done
vs=$("/c/Program Files (x86)/Microsoft Visual Studio/Installer/vswhere.exe" -latest -products '*' -property installationPath)
csc="$(cygpath -u "$vs")/MSBuild/Current/Bin/Roslyn/csc.exe"
work=$(cygpath -m "$out")
build() { name=$1; shift; "$csc" -nologo -o+ -platform:$platform -out:"$work/$name.exe" "$@"; }
build pilot PilotBench.cs "$work/CToolPilot.cs" "$work/CToolGuide.cs"
build approach ApproachBench.cs CToolApproachX.cs "$work/CToolGuide.cs"
build retry ApproachRetry.cs CToolApproachX.cs "$work/CToolGuide.cs"
# one after the other, running together would distort the times
for name in ${2:-pilot approach retry}; do "$out/$name.exe"; done
