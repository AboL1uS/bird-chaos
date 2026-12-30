#!/bin/bash
# u.sh <Метод> : запуск метода редактора без окна
P="$(cd "$(dirname "$0")" && pwd)"; W="$(cygpath -w "$P")"
"/c/Program Files/Unity/Hub/Editor/6000.3.10f1/Editor/Unity.exe" -batchmode -projectPath "$W" -executeMethod "$1" -logFile "$W\\Logs\\cli_$1.log" ${2:--quit}
echo "exit $?"
grep -aE "error CS|Shader error|Exception|\[BirdChaos\]|No valid Unity|Licens.*(fail|error)" "$P/Logs/cli_$1.log" | sort -u | head -${3:-25}
