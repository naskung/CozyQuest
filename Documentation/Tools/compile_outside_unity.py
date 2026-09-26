#!/usr/bin/env python3
"""Compiles CozyQuest's runtime and editor scripts with the Roslyn compiler bundled in Unity, without the editor.

It takes about six seconds and catches compiler errors before the open editor is asked to reload (which needs it to
gain focus). The references and defines come from the Assembly-CSharp*.csproj files Unity writes; the sources are
every .cs file under Assets/CozyQuest/Scripts and Assets/CozyQuest/Editor, so new files are included before Unity has
seen them. Output goes to Library/CompileCheck/.

    python3 Documentation/Tools/compile_outside_unity.py
"""
import glob, os, re, subprocess, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
VERSION = re.search(r"m_EditorVersion: (\S+)", open(os.path.join(ROOT, "ProjectSettings", "ProjectVersion.txt")).read()).group(1)
UNITY = "/Applications/Unity/Hub/Editor/%s/Unity.app/Contents/Resources/Scripting" % VERSION
DOTNET, CSC = UNITY + "/NetCoreRuntime/dotnet", UNITY + "/DotNetSdkRoslyn/csc.dll"
OUT = os.path.join(ROOT, "Library", "CompileCheck")


def build(project, sources, extra, out):
    text = open(os.path.join(ROOT, project)).read()
    hints = re.findall(r"<HintPath>(.*?)</HintPath>", text)
    defines = re.search(r"<DefineConstants>(.*?)</DefineConstants>", text).group(1)
    args = ["-nologo", "-target:library", "-langversion:9.0", "-nostdlib+", "-nowarn:0169,0649,0414,0618,0108,0114", "-define:" + defines, "-out:" + out]
    args += ["-r:" + h for h in hints + extra if os.path.exists(h)] + sources
    with open(out + ".rsp", "w") as rsp: rsp.write("\n".join('"%s"' % a if " " in a else a for a in args))
    result = subprocess.run([DOTNET, CSC, "@" + out + ".rsp"], capture_output=True, text=True, cwd=ROOT)
    errors = [line for line in result.stdout.splitlines() if " error " in line]
    print("%s: %s (%d errors)" % (project, "OK" if result.returncode == 0 else "FAILED", len(errors)))
    for line in errors[:60]: print("  " + line)
    return result.returncode == 0


os.makedirs(OUT, exist_ok=True)
runtime = sorted(glob.glob(ROOT + "/Assets/CozyQuest/Scripts/**/*.cs", recursive=True) + glob.glob(ROOT + "/Assets/TutorialInfo/Scripts/*.cs"))
editor = sorted(glob.glob(ROOT + "/Assets/CozyQuest/Editor/**/*.cs", recursive=True) + glob.glob(ROOT + "/Assets/TutorialInfo/Scripts/Editor/*.cs"))
ok = build("Assembly-CSharp.csproj", runtime, [], OUT + "/Assembly-CSharp.dll")
ok = ok and build("Assembly-CSharp-Editor.csproj", editor, [OUT + "/Assembly-CSharp.dll"], OUT + "/Assembly-CSharp-Editor.dll")
sys.exit(0 if ok else 1)
