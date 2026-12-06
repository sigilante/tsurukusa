# Profile mix.py for 150 s and print the 18 costliest functions.
# Usage: python3 diag/prof.py SOURCE ENTRY NDYN [STATIC-INPUT]
import sys, os, cProfile, pstats, threading, signal
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'rung2'))
M = __import__(os.environ.get('MIXMOD', 'mix'))
sys.argv = ['mix.py'] + sys.argv[1:]
sys.setrecursionlimit(1000000); threading.stack_size(1 << 29)
pr = cProfile.Profile()
def run():
    pr.enable()
    try: M.main()
    except BaseException as e: print('stopped', type(e), file=sys.stderr)
def stop():
    pr.disable(); pstats.Stats(pr, stream=sys.stdout).sort_stats('tottime').print_stats(40); sys.stdout.flush(); os._exit(0)
t = threading.Thread(target=run, daemon=True); t.start()
threading.Timer(150, stop).start()
t.join()
