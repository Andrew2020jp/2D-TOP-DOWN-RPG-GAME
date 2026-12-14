// Local Windows preview for the older Mono player in this repository.
// Run with Node 20+ and the .NET SDK: node Tools/WindowsPreview/build.mjs <new-directory> [demo-directory]
// A Unity Editor build uses the project scenes directly and does not need this tool.
import { execFileSync } from "node:child_process";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url));
const project = path.resolve(here, "../..");
const demo = path.resolve(process.argv[3] || path.join(project, "demo"));
const game = "2D TOP DOWN RPG GAME";
const data = game + "_Data";
const managed = path.join(demo, data, "Managed");
const sdk = execFileSync("dotnet", ["--list-sdks"], {encoding:"utf8"}).trim().split(/\r?\n/).pop();
const version = /^(\S+) \[(.+)\]$/.exec(sdk);
if (!version) throw new Error("Install the .NET SDK to compile the preview.");
const compiler = path.join(version[2], version[1], "Roslyn", "bincore", "csc.dll");
if (!process.argv[2]) throw new Error("Pass the path of a new output directory.");
const output = path.resolve(process.argv[2]);
if (fs.existsSync(output)) throw new Error("Output directory already exists: " + output);
if (!fs.existsSync(path.join(managed,"Assembly-CSharp.dll"))) throw new Error("Expected the project's original demo at " + demo);
const beneath = (parent,child) => {
    const p=path.relative(parent,child);
    return p !== ".." && !p.startsWith(".."+path.sep) && !path.isAbsolute(p);
};
if ([demo, path.join(project, "Assets")].some(dir=>beneath(dir,output)))
    throw new Error("Choose an output directory outside the player and Assets.");

// Keep the serialized layouts of the old player. Newly introduced fields
// continue to use their C# defaults. No changes are made to the Unity sources.
function adapt(file, source) {
    const fields = ["exitSound","healCooldown","spinAttackDamage","spinAttackRadius",
        "spinAttackCooldown","shieldDuration","shieldCooldown","damageReductionMultiplier",
        "shieldTintColor","staminaIconPrefab"];
    let text = source.replace(new RegExp("\\[SerializeField\\] (private \\w+ (?:"+
        fields.join("|")+")[ ;])","g"), "$1");
    text = text.replace(/public (WeaponAudioController audioController|List<BossCooldownConfig> bossCooldowns)/g,
        "[System.NonSerialized] public $1");
    function replace(before, after) {
        if (!text.includes(before)) throw new Error("Update the preview adapter for " + file);
        text = text.replaceAll(before,after);
    }
    switch (path.basename(file)) {
        case "Main Menu.cs":
            replace("private void Awake() => Cinderport.HarborGame.Bootstrap();",
                "private void Awake() { Cinderport.HarborGame.Bootstrap(); Cinderport.DesktopPlayer.Connect(); }");
            break;
        case "FlagRaiser.cs":
            // The old player predates the serialized path flag. The Crystal Knight
            // must still open the gates to Sunken Grove on a confirmed defeat.
            replace("if (isSpecialPathBlockerBoss)", "if (isSpecialPathBlockerBoss || GetComponent<CrystalKnightAI>())");
            text = text.replace(/public (string bossId|bool isSpecialPathBlockerBoss)/g,"[System.NonSerialized] public $1");
            break;
        case "PlayerHealth.cs":
        case "reset function.cs":
            text = text.replace(/public (CinemachineVirtualCamera vcam|GameObject player|string TOWN_TEXT|string spawnPointName)/g,
                "[System.NonSerialized] public $1");
            break;
        case "ActiveInventory.cs":
            replace("if (Instance != this) return;",
                "if (Instance != this) return; Cinderport.PreviewInventory.Complete(this);");
            break;
        case "PlayerController.cs":
            replace("base.Awake();",
                "base.Awake(); if (Instance == this && !GetComponent<PlayerStatManager>()) gameObject.AddComponent<PlayerStatManager>();");
            replace('Resources.Load<AudioClip>("SkillSfx/thunder")','Cinderport.DesktopPlayer.thunder');
            break;
        case "UIFade.cs":
            // The Reset button is already disabled on the source prefab.
            replace("private IEnumerator fadeRoutine;",`private IEnumerator fadeRoutine;
                protected override void Awake()
                {
                    base.Awake();
                    var obsolete = transform.Find("Reset Button");
                    if (obsolete) obsolete.gameObject.SetActive(false);
                }`);
            break;
        case "AreaExit.cs":
            replace('Resources.Load<AudioClip>("45_Landing_01")',"Cinderport.DesktopPlayer.landing");
            break;
        case "BossShrink.cs":
            // The old player's Grape Boss predates its BossCD and BossBuffs.
            // Give it the respawn timer and +3 stamina authored in Scene Boss 2.
            replace("flash = GetComponent<Flash>(); // --- NEW: Get the Flash component on startup ---",
                `flash = GetComponent<Flash>(); // --- NEW: Get the Flash component on startup ---
                if (!GetComponent<BossCD>()) gameObject.AddComponent<BossCD>().bossId = "GrapeBoss";
                if (!GetComponent<BossBuffs>()) gameObject.AddComponent<BossBuffs>().staminaIncrease = 3;`);
            break;
        case "CrystalKnightAI.cs":
            // Likewise restore the Crystal Knight's timer and +5 max HP from Scene Boss.
            replace("private void Awake()\n    {", `private void Awake()
    {
        if (name.StartsWith("Crystal Knight")) {
            if (!GetComponent<BossCD>()) gameObject.AddComponent<BossCD>().bossId = "CrystalKnight";
            if (TryGetComponent<FlagRaiser>(out var raiser) && string.IsNullOrEmpty(raiser.bossId)) raiser.bossId = "CrystalKnight";
            if (!GetComponent<BossBuffs>()) gameObject.AddComponent<BossBuffs>().hpIncrease = 5;
        }`);
            break;
        case "BossArt.cs":
            replace("c = Resources.Load<AudioClip>(path);",
                'c = path == "45_Landing_01" ? DesktopPlayer.landing : path == "SkillSfx/thunder" ? DesktopPlayer.thunder : Resources.Load<AudioClip>(path);');
            break;
        case "SkillCooldownUI.cs":
            replace('Resources.Load<Sprite>("SkillIcons/','Cinderport.HarborArt.Full("');
            replace('"SkillIcons/icon_', '"icon_');
            replace("Resources.Load<Sprite>(iconNames[i])","Cinderport.HarborArt.Full(iconNames[i])");
            break;
    }
    return text;
}

const temporary=fs.mkdtempSync(path.join(os.tmpdir(),"cinderport-"));
try {
    const args=["-nostdlib+","-nologo","-langversion:9","-target:library","-optimize+","-deterministic+",
        "-nowarn:0649,0414,0169","-out:Assembly-CSharp.dll",
        "-define:UNITY_2022_3_OR_NEWER;UNITY_STANDALONE;UNITY_STANDALONE_WIN;ENABLE_INPUT_SYSTEM;ENABLE_LEGACY_INPUT_MANAGER;CINDERPORT_DESKTOP_PREVIEW"];
    for (const dll of fs.readdirSync(managed).sort())
        if (dll.endsWith(".dll") && dll!=="Assembly-CSharp.dll")
            args.push('-r:"'+path.join(managed,dll)+'"');
    const assets=path.join(project,"Assets");
    for(const file of fs.readdirSync(assets,{recursive:true}).sort()) {
        if(!file.endsWith(".cs") || /(^|[\\/])Editor[\\/]/.test(file)) continue;
        const source=fs.readFileSync(path.join(assets,file),"utf8");
        const target=path.join(temporary,file);
        fs.mkdirSync(path.dirname(target),{recursive:true});
        fs.writeFileSync(target,adapt(file,source));
        args.push('"'+file+'"');
    }
    for (const file of ["DesktopPlayer.cs", "PreviewInventory.cs"]) {
        fs.copyFileSync(path.join(here,file),path.join(temporary,file));
        args.push(file);
    }
    fs.writeFileSync(path.join(temporary,"preview.rsp"),args.join("\n"));
    execFileSync("dotnet",[compiler,"@preview.rsp"],{cwd:temporary,stdio:"inherit"});

    fs.mkdirSync(path.dirname(output),{recursive:true});
    fs.mkdirSync(output);
    for(const file of [game+".exe",data,"MonoBleedingEdge","UnityPlayer.dll","UnityCrashHandler64.exe"])
        fs.cpSync(path.join(demo,file),path.join(output,file),{recursive:true});
    fs.copyFileSync(path.join(temporary,"Assembly-CSharp.dll"),path.join(output,data,"Managed","Assembly-CSharp.dll"));
    const streaming=path.join(output,data,"StreamingAssets","Cinderport");
    fs.mkdirSync(streaming,{recursive:true});
    function copy(file) {
        fs.copyFileSync(path.join(assets,file),path.join(streaming,path.basename(file)));
    }
    for(const image of fs.readdirSync(path.join(assets,"StreamingAssets","Cinderport")))
        if(image.endsWith(".png")) copy("StreamingAssets/Cinderport/"+image);
    fs.cpSync(path.join(assets,"StreamingAssets","Cinderport","Music"), path.join(streaming,"Music"), {
        recursive:true, filter:source=>!source.endsWith(".meta")
    });
    for(const image of ["slot_box","slot_outline","icon_heal","icon_lightning","icon_shield"])
        copy("Resources/SkillIcons/"+image+".png");
    for (const image of ["GoldGun", "GoldBullet"]) copy("Sprites/GoldGun/"+image+".png");
    for (const sound of ["Resources/SkillSfx/thunder.wav","Resources/45_Landing_01.wav",
        "Audio/BGM/clouds-67847.mp3","Audio/BGM/to-adventure-193760.mp3"]) copy(sound);
    fs.copyFileSync(path.join(project,"README.md"),path.join(output,"README.md"));
    fs.copyFileSync(path.join(here,"Play.txt"),path.join(output,"Play.txt"));
    console.log(path.join(output,game+".exe"));
} finally {
    fs.rmSync(temporary,{recursive:true,force:true});
}
