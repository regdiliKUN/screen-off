"""Verify that SC_MONITORPOWER/MONITOR_OFF actually blanks this machine's
screen. Auto-wakes after 4 seconds so the test is non-intrusive."""
import ctypes
import threading
import time
from ctypes import wintypes

u32 = ctypes.windll.user32

u32.SendMessageW.argtypes = [wintypes.HWND, wintypes.UINT,
                             ctypes.c_size_t, ctypes.c_size_t]
u32.SendMessageW.restype = ctypes.c_ssize_t

HWND_BROADCAST = 0xFFFF
WM_SYSCOMMAND = 0x0112
SC_MONITORPOWER = 0xF170
MONITOR_OFF = 2
MOUSEEVENTF_MOVE = 0x0001


def screen_off():
    print('[t=2s] SendMessageW(HWND_BROADCAST, WM_SYSCOMMAND, SC_MONITORPOWER, 2)', flush=True)
    r = u32.SendMessageW(HWND_BROADCAST, WM_SYSCOMMAND, SC_MONITORPOWER, MONITOR_OFF)
    print('       returned %d  (screen should be dark now)' % r, flush=True)


def wake():
    print('[t=6s] waking up via simulated mouse movement ...', flush=True)
    for _ in range(3):
        u32.mouse_event(MOUSEEVENTF_MOVE, 2, 0, 0, 0)
        time.sleep(0.05)
        u32.mouse_event(MOUSEEVENTF_MOVE, -2, 0, 0, 0)
        time.sleep(0.05)


print('TEST: monitor will go dark at t=2s and come back at t=6s', flush=True)
threading.Timer(2, screen_off).start()
threading.Timer(6, wake).start()
time.sleep(8)
print('TEST DONE - if the screen blinked, the mechanism works.', flush=True)
