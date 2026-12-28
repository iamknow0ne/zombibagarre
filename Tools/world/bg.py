#!/usr/bin/env python3
"""bg.py out.txt command...   runs a command on its own, so that it outlives the terminal that started it. Prints its pid."""
import os, subprocess, sys
print(subprocess.Popen(sys.argv[2:], stdout=open(sys.argv[1], 'w'), stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL, start_new_session=True, env=dict(os.environ, UNITY_MCP_ALLOW_BATCH='1')).pid)
