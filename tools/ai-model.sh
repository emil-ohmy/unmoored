#!/usr/bin/env bash
# The generated-model pipeline (tools/ai/pipeline.py, run with Blender's Python). See its docstring.
#   tools/ai-model.sh status | prompts | concept <name> [count] [pro|flash|flux] | pick <name> <n> | mark <name> <stage>
set -euo pipefail
source "$(dirname "$0")/env.sh"
"$BLENDER_PY" "$ROOT/tools/ai/pipeline.py" "$@"
