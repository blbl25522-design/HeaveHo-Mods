#!/bin/sh
# Build with the .NET Framework C# compiler that ships with Windows.
# usage: GAME="D:/SteamLibrary/steamapps/common/Heave Ho" sh build.sh
# Needs BepInEx 5 installed in the game folder (for BepInEx.dll and 0Harmony.dll).
G="${GAME:-C:/Program Files (x86)/Steam/steamapps/common/Heave Ho}"
M="$G/HeaveHo_Data/Managed"
OUT="HeaveHo8Players.dll"
{ echo "-nologo -nostdlib -target:library -optimize -out:\"$OUT\""
for r in mscorlib System System.Core netstandard UnityEngine UnityEngine.CoreModule UnityEngine.Physics2DModule UnityEngine.UI UnityEngine.UIModule UnityEngine.TextRenderingModule UnityEngine.InputModule UnityEngine.IMGUIModule UnityEngine.AnimationModule Assembly-CSharp Assembly-CSharp-firstpass Rewired_Core BitCode BitCode.AssetManagement; do echo "-r:\"$M/$r.dll\""; done
echo "-r:\"$G/BepInEx/core/BepInEx.dll\""; echo "-r:\"$G/BepInEx/core/0Harmony.dll\""
echo "\"EightPlayers.cs\""; } > build.rsp
/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe -noconfig @build.rsp
