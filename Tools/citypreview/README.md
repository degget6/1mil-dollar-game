# Мапи без Unity

Збирає генератор міст (`Assets/City/Editor`) звичайним компілятором C# і малює картинки: видно мапу за кілька секунд, без Mac.

- `Tools/citypreview/build.sh` збирає `/tmp/pv/out/city.dll` (інша папка: `PV=...`). Потрібні dotnet 10 і python з Pillow.
- `cd /tmp/pv; dotnet out/city.dll <номер мапи 1-6> out/<папка>` робить мапу й друкує перевірку сітки, трикутники, ліхтарі. `out/<папка>/map.bytes` це той самий `citymapN.bytes` для лави.
- `W=640 H=360 python3 <репозиторій>/Tools/citypreview/look.py out/<папка> out/x.jpg <стовпців> назва:x,z,yaw,pitch ... air_назва:cx,cy,cz,tx,ty,tz top` малює знімки (потрібен `bpy` 5.x). Жовтий брусок зросту героїні. `top` це вид згори, `CUT=9` зрізає все вище 9 м.
- `shim/U.cs` підміняє математику рушія. Кольори трохи темніші, ніж у грі.
