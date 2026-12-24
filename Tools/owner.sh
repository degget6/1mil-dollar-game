#!/bin/bash
# Exit 0 when the owner's own game (Builds/Vesper Last Night.app of the main folder, before build 3.7 NightDelivery.app) is running: then nothing heavy may start. Looks at the program itself, so a shell that only mentions the path does not count.
ps -axo comm= | grep -qE "^/Users/bogdanvasylenko/Desktop/1mil dollar game/Builds/(Vesper Last Night|NightDelivery)\.app/"
