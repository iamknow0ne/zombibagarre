#!/usr/bin/env python3
"""bg.py log command...   runs a command on its own, so closing the shell that asked does not end it"""
import subprocess, sys
p = subprocess.Popen(sys.argv[2:], stdout=open(sys.argv[1], 'w'), stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL, start_new_session=True); print(p.pid)
