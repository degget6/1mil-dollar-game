#!/bin/bash
# Exit 0 when the owner's own game (Builds/NightDelivery.app of the main folder) is running: then nothing heavy may start. Looks at the program itself, so a shell that only mentions the path does not count.
ps -axo comm= | grep -q "^/Users/bogdanvasylenko/Desktop/1mil dollar game/Builds/NightDelivery.app/"
