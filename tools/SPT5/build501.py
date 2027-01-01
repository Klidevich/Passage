"""Build the Passage 0.8.5 SPT 5 port from the original release assets and local references."""
import argparse, hashlib, json, os, shutil, subprocess, sys, tempfile, zipfile
from pathlib import Path
from trees import generate
from lighting501 import verify_lighting
from yard160 import package as package_yard

ROOT=Path(__file__).resolve().parents[2]
BASE_SHA="5e6bd6b5ad8ad70bdf0057b4f3ca260c0d72a552dce02ca28825a23f973a0750"
RUNTIME='BepInEx/plugins/Passage/'
SERVER='SPT_Runtime/user/mods/PassazhLoot/'
NAME='Passage-0.8.5-SPT-5.0.1'
def sha(path):
    with open(path,'rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def run(*cmd,cwd=ROOT):
    subprocess.run(list(map(str,cmd)),check=True,cwd=cwd)
def readers(sdk):
    commit=subprocess.check_output(['git','-C',sdk,'rev-parse','HEAD'],text=True).strip()
    if commit!='033b527ba28908ae962da89d72622154215090f1':raise ValueError("Expected Mapping SDK 1.9.3")
    scratch=ROOT/'.build'
    scratch.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=scratch) as tmp:
        target=Path(tmp)/'readers'
        target.mkdir()
        for key in ('Audio','Files','Index','Models','Scripts'):
            name='TarkovGame'+key+'.cs'
            text=(sdk/'Unity/TushonkaMappingSDK/Assets/TarkovSDK/Editor'/name).read_text('utf-8-sig')
            if key=='Index':
                assert text.count('public sealed class GameSceneTree')==1
                text=text.replace('public sealed class GameSceneTree','public sealed partial class GameSceneTree')
            (target/name).write_text(text,encoding="utf-8",newline="\n")
        run('git','apply','--no-index','--directory='+target.relative_to(ROOT).as_posix(),'tools/TarkovGameModels.patch','tools/TarkovGameFiles.patch')
        generate(sdk,target)
        assert len(list(target.glob('*.cs')))==6
        shutil.copytree(target,scratch/'readers',dirs_exist_ok=True)
def build(game):
    for proj in ('Runtime/Passage.csproj','Server/PassazhLoot.csproj'):
        run('dotnet','build',proj,'-c','Release','-p:GameRoot='+str(game),'-v:q','--nologo')
def stage(archive,dest,bundles):
    if sha(archive)!=BASE_SHA: raise ValueError("Passage 0.8.3 beta release SHA-256 mismatch")
    with zipfile.ZipFile(archive) as z:
        old=json.loads(z.read('Passage/files.json'))
        replacements={}
        prefix='BepInEx/plugins/CustomMapLoader/bundles/maps/'
        for name in ('passazh.bundle','passazh_scenes.bundle','passazh_audio/passazh.audiobakedata'):
            src=bundles/name
            if prefix+name not in old or not src.is_file() or src.stat().st_size==0:
                raise ValueError('Missing Unity 6 output: '+name)
            if name.endswith('.bundle'):
                with src.open('rb') as stream:
                    if b'6000.5.7f1' not in stream.read(96):
                        raise ValueError('Unexpected Unity version: '+name)
            replacements[prefix+name]=src
        verify_lighting(bundles/'passazh_scenes.bundle')
        export='SPT_Runtime/user/mods/CustomMapLoader/maps/passazh/sdk_export.json'
        fresh=json.loads((bundles/'passazh/sdk_export.json').read_text(encoding='utf-8-sig'))
        reference=json.loads(z.read(export))
        if fresh['MapId']!='passazh' or fresh['LootSpawns']:
            raise ValueError('Expected the Passage authoring export without runtime loot')
        fresh['LootSpawns']=json.loads((ROOT/'Server/LootSpawns.json').read_text(encoding='utf-8-sig'))
        def stable(data):
            return {k:v for k,v in data.items() if k!='UnixDateTime'}
        if stable(fresh)!=stable(reference):
            raise ValueError('Generated map data differs from the verified Passage 0.8.3 release')
        for plan in ('Passage/Passage-Overview.jpg','Passage/Passage-Basement.jpg'):
            old[plan]=hashlib.sha256(z.read(plan)).hexdigest()
        for key,h in old.items():
            f=dest/key
            if not f.resolve().is_relative_to(dest.resolve()): raise ValueError(key)
            f.parent.mkdir(parents=True,exist_ok=True)
            if key == prefix+'passazh_scenes.bundle':
                package_yard(replacements[key],f)
                verify_lighting(f)
            elif key in replacements:
                shutil.copyfile(replacements[key],f)
            elif key==export:
                f.write_text(json.dumps(fresh,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
            elif key==RUNTIME+'Passage.Runtime.dll':
                shutil.copyfile(ROOT/'Runtime/bin/Release/net10.0/Passage.Runtime.dll',f)
            elif key==SERVER+'PassazhLoot.dll':
                shutil.copyfile(ROOT/'Server/bin/Release/net10.0/PassazhLoot.dll',f)
            elif key.startswith(RUNTIME):
                shutil.copyfile(ROOT/'Data'/f.name,f)
            else:
                if not f.exists() or sha(f)!=h:
                    with z.open(key) as origin, f.open('wb') as out:shutil.copyfileobj(origin,out)
                if sha(f)!=h:raise ValueError('Bad asset '+key)
    manifest={k:sha(dest/k) for k in sorted(old)}
    assert len(manifest)==19 and sum(manifest[k]!=old[k] for k in manifest)>=2
    (dest/'Passage/files.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
    (dest/'Passage/SHA256SUMS.txt').write_text(''.join(f'{v}  {k}\n' for k,v in manifest.items()),encoding='ascii',newline='\n')
    return manifest
def pack(dest,manifest):
    zipname=ROOT/'dist'/(NAME+'.zip')
    zipname.parent.mkdir(exist_ok=True)
    members=sorted([*manifest,'Passage/files.json','Passage/SHA256SUMS.txt'])
    with zipfile.ZipFile(zipname,'w',zipfile.ZIP_DEFLATED,compresslevel=5) as z:
        for name in members:z.write(dest/name,name)
    with zipfile.ZipFile(zipname) as z:
        assert sorted(z.namelist())==members
        for key,h in manifest.items():
            with z.open(key) as f:assert hashlib.file_digest(f,'sha256').hexdigest()==h
    zipname.with_suffix('.sha256').write_text(sha(zipname)+'  '+zipname.name+'\n',encoding='ascii')
    print(zipname,sha(zipname))
if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--sdk',type=Path,required=True)
    parser.add_argument('--game',type=Path,required=True)
    parser.add_argument('--release',type=Path,required=True)
    parser.add_argument('--stage-only',action='store_true')
    parser.add_argument('--reuse-readers',action='store_true')
    parser.add_argument('--unity6-bundles',type=Path,required=True,help='Native Factory Day maps directory produced by PassazhBuild.Build')
    args=parser.parse_args()
    if not args.reuse_readers:readers(args.sdk.resolve())
    build(args.game.resolve())
    dest=ROOT/'.build'/'spt501'
    manifest=stage(args.release.resolve(),dest,args.unity6_bundles)
    if not args.stage_only:pack(dest,manifest)
    print('Staged', len(manifest),'client',manifest[RUNTIME+'Passage.Runtime.dll'],'server',manifest[SERVER+'PassazhLoot.dll'])
