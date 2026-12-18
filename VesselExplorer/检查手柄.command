#!/bin/zsh
set -eu
cd "$(dirname "$0")"
export PATH="/opt/homebrew/bin:/usr/local/bin:$HOME/.pico/bin:$HOME/Library/Android/sdk/platform-tools:$PATH"
export PICO_HOME="${PICO_HOME:-$HOME/Library/PICO/sdk}"
exec python3 -B -u Tools/run_local.py --check-keys "$@"
