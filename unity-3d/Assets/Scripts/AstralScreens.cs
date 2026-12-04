using System.Collections.Generic;
using UnityEngine;
namespace LostRealms {
 // Astral Sanctum screens (Antigravity's open-world design): the title card over the key art and the tabbed
 // Sanctuary. The previous layouts stay in RealmGame as the fallback when AstralUI.Ready is false.
 public partial class RealmGame {
  readonly Dictionary<(GUIStyle,Color32,TextAnchor),GUIStyle> astralStyles=new Dictionary<(GUIStyle,Color32,TextAnchor),GUIStyle>();
  GUIStyle AS(GUIStyle source,Color color,TextAnchor anchor=TextAnchor.MiddleCenter){
   var key=(source,(Color32)color,anchor);if(astralStyles.TryGetValue(key,out var s))return s;
   s=new GUIStyle(source){alignment=anchor};s.normal.textColor=color;astralStyles[key]=s;return s;
  }
  int sanctuaryTab,loadingFrames;

  // Loading card (open-world OpenWorldAstralLoading): drawn for two frames before a chapter builds, so the
  // synchronous build freezes behind it instead of behind a half-pressed menu.
  void AstralLoading(int chapter){
   if(bgMainMenu)GUI.DrawTexture(new Rect(0,0,1280,720),bgMainMenu,ScaleMode.ScaleAndCrop);
   Box(new Rect(0,0,1280,720),AstralUI.Veil);
   var astrolabe=AstralUI.Tex("sanctum_astrolabe");
   if(astrolabe){var m=GUI.matrix;GUIUtility.RotateAroundPivot(Time.unscaledTime*12f%360f,new Vector2(640,330));GUI.color=new Color(1,1,1,.28f);GUI.DrawTexture(new Rect(440,130,400,400),astrolabe,ScaleMode.ScaleToFit);GUI.color=Color.white;GUI.matrix=m;}
   AstralUI.Board(new Rect(330,206,620,288));
   int c=Mathf.Clamp(chapter,1,Campaign.Chapters);
   Text(350,230,580,24,$"CHAPTER {c:00}",AS(smallC,AstralUI.Cyan));
   Text(350,256,580,54,Titles[c-1],AS(titleC,AstralUI.GoldBright));
   Text(350,312,580,22,Realms[Mathf.Clamp(Campaign.RealmFor(c),0,Realms.Length-1)],AS(tinyC,AstralUI.Silver));
   AstralUI.Rule(new Rect(440,342,400,12));
   float frac=IsLoadingChapter?Mathf.Clamp01(LoadingProgress):0.65f;
   HudMeter(new Rect(390,366,500,14),frac,AstralUI.Cyan);
   Text(350,388,580,24,IsLoadingChapter?LoadingStage:"Entering the realm...",AS(smallC,AstralUI.Ivory));
   if(!string.IsNullOrEmpty(LoadingTip))Text(360,418,560,48,LoadingTip,AS(tinyC,AstralUI.Silver));
  }
  GUIStyle languageStyle;GUIStyle LanguageStyle=>languageStyle??=new GUIStyle(smallC){font=GameLanguage.ArabicFont};

  // A chamfered tab with a persistent selected state (bronze + gold text), as in the open-world settings.
  bool AstralTab(Rect r,string text,bool selected,GUIStyle st=null){
   bool hover=r.Contains(Event.current.mousePosition);
   AstralUI.Slice(r,selected||hover?"sanctum_tab_on":"sanctum_tab_off",GUI.enabled?Color.white:new Color(.6f,.6f,.6f,1));
   var style=AS(st??smallC,selected?AstralUI.GoldBright:AstralUI.Ivory);
   var tr=new Rect(r.x+8,r.y+3,r.width-16,r.height-6);GameLanguage.Label(tr,text,FitText(style,tr,text));
   return GUI.Button(r,GUIContent.none,GUIStyle.none);
  }
  void AstralCurrency(Rect r){
   AstralUI.Recess(r);float x=r.x+18,y=r.y+(r.height-22)*.5f;
   if(iconCoin)GUI.DrawTexture(new Rect(x,y,22,22),iconCoin,ScaleMode.ScaleToFit);
   Text(x+28,y,90,22,Save.coins.ToString(),AS(tinyC,AstralUI.GoldBright,TextAnchor.MiddleLeft));x+=r.width*.36f;
   if(iconGem)GUI.DrawTexture(new Rect(x,y,22,22),iconGem,ScaleMode.ScaleToFit);
   Text(x+28,y,80,22,Save.gems.ToString(),AS(tinyC,AstralUI.Cyan,TextAnchor.MiddleLeft));x+=r.width*.3f;
   if(iconStar)GUI.DrawTexture(new Rect(x,y,22,22),iconStar,ScaleMode.ScaleToFit);
   Text(x+28,y,90,22,TotalStars()+"/"+Campaign.Stars,AS(tinyC,AstralUI.Ivory,TextAnchor.MiddleLeft));
  }

  readonly Texture2D[] astralJourneyIcons=new Texture2D[3];
  readonly string[] astralJourneyValues=new string[3];
  static readonly string[] AstralSanctuaryTabs={"BLESSINGS","COLLECTIONS","SETTINGS"};
  static readonly string[] AstralGraphicsTiers={"LOW","BALANCED","HIGH","ULTRA"};

  // Title: a framed card over the key art (open-world "Astral Sanctum" title layout).
  void AstralMainMenu(){
   LanguageButton();
   AstralUI.Board(new Rect(756,58,452,600));
   Text(780,88,404,24,"LEGENDS OF THE",AS(smallC,AstralUI.Cyan));
   Text(780,110,404,66,"LOST REALMS",titleC);
   Text(780,174,404,22,"A 3D ADVENTURE",AS(tinyC,AstralUI.Silver));
   AstralUI.Rule(new Rect(812,202,340,14));
   Text(780,220,404,26,"The Heart of Realms is waiting.",AS(smallC,AstralUI.Ivory));
   AstralUI.Recess(new Rect(792,256,380,40));
   float x=808;
   Text(x,265,120,22,$"{Save.unlocked}/{Campaign.Chapters} CHAPTERS",AS(tinyC,AstralUI.Silver,TextAnchor.MiddleLeft));x+=128;
   astralJourneyIcons[0]=iconStar;astralJourneyIcons[1]=iconCoin;astralJourneyIcons[2]=iconGem;
   astralJourneyValues[0]=TotalStars().ToString();astralJourneyValues[1]=Save.coins.ToString();astralJourneyValues[2]=Save.gems.ToString();
   for(int i=0;i<3;i++){
    if(astralJourneyIcons[i])GUI.DrawTexture(new Rect(x,265,22,22),astralJourneyIcons[i],ScaleMode.ScaleToFit);
    Text(x+26,265,58,22,astralJourneyValues[i],AS(tinyC,i==2?AstralUI.Cyan:AstralUI.GoldBright,TextAnchor.MiddleLeft));x+=80;
   }
   if(MenuButton(new Rect(800,314,364,58),"CONTINUE JOURNEY",primary:true))RequestChapter(Save.unlocked);
   if(MenuButton(new Rect(800,384,364,50),"REALM ATLAS"))Screen=GameScreen.Map;
   if(MenuButton(new Rect(800,444,178,50),"SANCTUARY"))Screen=GameScreen.Settings;
   if(MenuButton(new Rect(986,444,178,50),"3D HUB"))EnterSanctumHub();
   if(MenuButton(new Rect(800,504,178,50),"ENDGAME"))OpenEndgame(0);
   if(MenuButton(new Rect(986,504,178,50),"NEW JOURNEY"))RequestNewJourney();
   DeveloperModeButton(new Rect(800,566,364,44));
   if(!string.IsNullOrEmpty(ChapterLoadError))Text(60,550,640,48,ChapterLoadError,AS(smallC,AstralUI.Cinnabar,TextAnchor.MiddleLeft));
   AstralUI.Recess(new Rect(60,606,600,38));
   Text(78,614,570,22,"Flame, frost and gale wake the six lost realms.",AS(smallC,AstralUI.Ivory,TextAnchor.MiddleLeft));
   Text(60,664,680,20,DeveloperMode?"TEST SESSION   •   NORMAL JOURNEY SAVE UNCHANGED":"LOST REALMS   •   ASTRAL SANCTUM   •   V"+Application.version,AS(tinyC,AstralUI.Silver,TextAnchor.MiddleLeft));
  }

  // Sanctuary: a left tab column (Blessings / Collections / Settings) and a content pane, as in the open-world
  // Astral Sanctum Sanctuary. Every purchase and toggle keeps the exact rules of the previous single-page layout.
  void AstralSanctuary(){
   AstralUI.Board(new Rect(60,58,1160,632));LanguageButton();
   Text(100,74,340,46,"Sanctuary",AS(title,AstralUI.GoldBright,TextAnchor.MiddleLeft));
   if(MenuButton(new Rect(454,78,176,40),"ENTER 3D HUB",smallBtn:true,st:tinyC))EnterSanctumHub();
   AstralCurrency(new Rect(644,78,388,40));
   if(MenuButton(new Rect(1046,78,140,40),"BACK"))Screen=GameScreen.Menu;
   AstralUI.Rule(new Rect(100,126,1080,12));
   for(int i=0;i<3;i++)if(AstralTab(new Rect(100,158+i*62,220,50),AstralSanctuaryTabs[i],sanctuaryTab==i)){sanctuaryTab=i;Sound("power_select");}
   Box(new Rect(346,152,1,516),AstralUI.GoldHairline);
   if(sanctuaryTab==0)AstralBlessings();else if(sanctuaryTab==1)AstralCollections();else AstralSettings();
  }
  void AstralBlessings(){
   int best=Save.healthRank<3?0:Save.arsenalRank<3?1:Save.powerRank<3?2:Save.aetherRank<3?3:Save.moxieRank<3?4:Save.tempoRank<3?5:Save.windRank<3?6:-1;
   BlessingRow(0,"VITALITY",$"+{Save.healthRank} HP",ref Save.healthRank,50+Save.healthRank*40,true,best==0);
   BlessingRow(1,"ARSENAL",$"+{Save.arsenalRank*8}% weapon damage",ref Save.arsenalRank,80+Save.arsenalRank*60,true,best==1);
   BlessingRow(2,"POWER",$"+{Save.powerRank*20}% elemental power",ref Save.powerRank,3+Save.powerRank*2,false,best==2);
   BlessingRow(3,"AETHER",$"+{Save.aetherRank*25}% energy regen",ref Save.aetherRank,4+Save.aetherRank*2,false,best==3);
   BlessingRow(4,"MOXIE",$"+{Save.moxieRank} air dash",ref Save.moxieRank,5+Save.moxieRank*2,false,best==4);
   BlessingRow(5,"TEMPO",$"+{Save.tempoRank*15}% counter damage",ref Save.tempoRank,5+Save.tempoRank*2,false,best==5);
   BlessingRow(6,"REVIVE",$"{Save.windRank} revives per chapter",ref Save.windRank,7+Save.windRank*3,false,best==6);
  }
  void BlessingRow(int row,string name,string effect,ref int rank,int cost,bool gold,bool recommended){
   float y=152+row*74;AstralUI.Card(new Rect(374,y,806,66),recommended&&rank<3);
   Text(396,y+8,260,26,name,AS(small,AstralUI.GoldBright,TextAnchor.MiddleLeft));
   Text(396,y+34,300,22,effect,AS(tinyC,AstralUI.Silver,TextAnchor.MiddleLeft));
   for(int i=0;i<3;i++)AstralUI.Medallion(new Rect(708+i*36,y+16,32,32),iconStar,i<rank);
   if(recommended&&rank<3)Text(824,y+22,150,22,"RECOMMENDED",AS(tinyC,AstralUI.Cyan));
   bool maxed=rank>=3;string price=maxed?"MAXED":cost+(gold?" Gold":" Gems");
   bool afford=gold?Save.coins>=cost:Save.gems>=cost;
   if(AstralTab(new Rect(990,y+11,170,44),price,maxed)&&!maxed){
    if(afford){if(gold)Save.coins-=cost;else Save.gems-=cost;rank++;Persist();Sound("upgrade");}else Sound("power_fail");
   }
  }
  void AstralCollections(){
   var items=new (string label,string sub,System.Action open)[]{
    ("TREASURE VAULT","Chests and rare finds",()=>{showVault=true;vaultState=VaultState.Browse;vaultReturn=GameScreen.Settings;}),
    ($"ARSENAL ({Save.weapons.Count})","Weapons collected",()=>{showArsenal=true;arsenalPage=0;arsenalReturn=GameScreen.Settings;}),
    ($"WARDROBE ({Save.skins.Count}/{SkinCatalog.Count})","Outfits for Aster",()=>{showSkins=true;skinPage=Save.equippedSkin/5;skinReturn=GameScreen.Settings;}),
    ($"BESTIARY ({Codex.Discovered(Save)}/{Codex.Kinds})","Creatures of the realms",()=>{showCodex=true;codexPage=0;codexReturn=GameScreen.Settings;}),
    ($"ACHIEVEMENTS ({Codex.UnlockedCount(Save)}/{Codex.All.Length})","Deeds and rewards",()=>{showAchievements=true;achievementsPage=0;achievementsReturn=GameScreen.Settings;}),
    ("MASTERY & RELICS","Shape your build",()=>OpenBuild()),
    ("FORGE & LOADOUTS","Temper blades, runes & presets",()=>OpenBuild(3)),
    ("LYRA / WAYFINDER QUEST","The wayfinder's commission",()=>OpenBuild(2)),
    ("RIFT & PANTHEON","Endless spire, vows & medals",()=>OpenEndgame(0)),
   };
   for(int i=0;i<items.Length;i++){
    float x=374+(i%3)*272,y=160+(i/3)*126;Rect r=new Rect(x,y,262,112);
    bool hover=r.Contains(Event.current.mousePosition);AstralUI.Card(r,hover);
    Text(x+14,y+26,234,30,items[i].label,AS(smallC,hover?AstralUI.GoldBright:AstralUI.Ivory));
    Text(x+14,y+62,234,24,items[i].sub,AS(tinyC,AstralUI.Silver));
    if(GUI.Button(r,GUIContent.none,GUIStyle.none)){items[i].open();Sound("power_select");}
   }
  }
  static readonly string[] AstralSettingsTabs={"GENERAL","DISPLAY","CONTROLS","ACCESSIBILITY"};
  static readonly string[] DisplayModeNames={"BORDERLESS","FULLSCREEN","WINDOWED"};
  void AstralSettings(){
   for(int t=0;t<4;t++){
    if(AstralTab(new Rect(374+t*204,146,196,36),AstralSettingsTabs[t],settingsSubTab==t)){
     settingsSubTab=t;rebindingAction=-1;Sound("power_select");
    }
   }
   AstralUI.Rule(new Rect(374,188,806,8));
   if(settingsSubTab==0){
    Text(374,198,806,22,"GRAPHICS QUALITY",AS(smallC,AstralUI.GoldWarm));
    for(int i=0;i<4;i++)if(AstralTab(new Rect(398+i*196,224,180,42),AstralGraphicsTiers[i],(int)RealmGraphics.Current==i)){Save.graphicsTier=i;Save.postFx=i!=0;RealmGraphics.Apply(i);Persist();Sound("power_select");}
    AstralUI.Rule(new Rect(470,272,612,10));
    Text(374,284,806,22,"AUDIO & FEEL",AS(smallC,AstralUI.GoldWarm));
    if(AstralTab(new Rect(398,312,180,40),"MUSIC: "+(Save.music?"ON":"OFF"),Save.music)){Save.music=!Save.music;Persist();}
    if(AstralTab(new Rect(588,312,180,40),"SOUND: "+(Save.sound?"ON":"OFF"),Save.sound)){Save.sound=!Save.sound;Persist();}
    if(AstralTab(new Rect(778,312,185,40),"HAPTICS: "+(Save.haptics?"ON":"OFF"),Save.haptics)){Save.haptics=!Save.haptics;Persist();}
    if(AstralTab(new Rect(973,312,187,40),"LOCK: "+(Save.softLock?"ON":"OFF"),Save.softLock)){Save.softLock=!Save.softLock;Persist();}
    if(AstralTab(new Rect(398,358,180,38),"MASTER "+Mathf.RoundToInt(Save.masterVolume*100f)+"%",Save.masterVolume>0f)){Save.masterVolume=NextVolumeStep(Save.masterVolume);Persist();Sound("power_select");}
    if(AstralTab(new Rect(588,358,180,38),"MUSIC "+Mathf.RoundToInt(Save.musicVolume*100f)+"%",Save.musicVolume>0f)){Save.musicVolume=NextVolumeStep(Save.musicVolume);Persist();Sound("power_select");}
    if(AstralTab(new Rect(778,358,185,38),"SFX "+Mathf.RoundToInt(Save.sfxVolume*100f)+"%",Save.sfxVolume>0f)){Save.sfxVolume=NextVolumeStep(Save.sfxVolume);Persist();Sound("power_select");}
    if(AstralTab(new Rect(973,358,187,38),"AMB "+Mathf.RoundToInt(Save.ambienceVolume*100f)+"%",Save.ambienceVolume>0f)){Save.ambienceVolume=NextVolumeStep(Save.ambienceVolume);Persist();Sound("power_select");}
    if(AstralTab(new Rect(588,402,375,36),"SCREEN SHAKE: "+(Save.shake?"ON":"OFF"),Save.shake)){Save.shake=!Save.shake;Persist();}
    AstralUI.Rule(new Rect(470,444,612,10));
    Text(374,456,806,22,"LANGUAGE",AS(smallC,AstralUI.GoldWarm));
    if(AstralTab(new Rect(530,484,250,42),"English",!GameLanguage.IsArabic)&&GameLanguage.IsArabic){GameLanguage.SetArabic(false);Sound("power_select");}
    if(AstralTab(new Rect(796,484,250,42),"العربية",GameLanguage.IsArabic,LanguageStyle)&&!GameLanguage.IsArabic){GameLanguage.SetArabic(true);Sound("power_select");}
    if(AstralTab(new Rect(398,538,260,40),$"DIFFICULTY: {EndgameSystem.DifficultyName(EndgameSystem.EffectiveDifficulty(Save))}",Save.difficultyTier!=1)){
     int maxTier=EndgameSystem.IsAscendedUnlocked(Save)?3:2;
     Save.difficultyTier=(Save.difficultyTier+1)%(maxTier+1);
     Persist();Sound("power_select");
    }
    if(AstralTab(new Rect(668,538,160,40),$"SAVE SLOT {ActiveSaveSlot+1}/3",true)){
     SwitchSaveSlot((ActiveSaveSlot+1)%AtomicSaveStore.SlotCount);
     Sound("power_select");
    }
    var consent=PlatformServices.Consent.State;
    string cLabel=consent==ConsentState.Personalized?"ADS: PERSONAL":consent==ConsentState.NonPersonalized?"ADS: BASIC":"ADS: SET PRIVACY";
    if(AstralTab(new Rect(838,538,166,40),cLabel,consent!=ConsentState.Unknown)){
     var next=consent==ConsentState.Personalized?ConsentState.NonPersonalized:ConsentState.Personalized;
     PlatformServices.Consent.SetConsent(next);Sound("power_select");
    }
    bool sup=Save.supporterPackOwned;
    if(AstralTab(new Rect(1012,538,148,40),sup?"CROWN OWNED":"SUPPORTER $2.99",sup)){
     if(!sup)PlatformServices.Store.Purchase(LocalStoreService.SupporterSku,ok=>{if(ok){Save.supporterPackOwned=true;Save.gems+=150;Persist();Sound("upgrade");Tell("Supporter Crown unlocked! Ads removed + 150 Gems",4f);}});
    }
    DeveloperModeButton(new Rect(580,598,412,44));
   }else if(settingsSubTab==1){
    Text(374,202,806,24,"DISPLAY & CAMERA",AS(smallC,AstralUI.GoldWarm));
    if(AstralTab(new Rect(398,236,370,44),"DISPLAY: "+DisplayModeNames[Mathf.Clamp(Save.displayMode,0,2)],true)){Save.displayMode=(Save.displayMode+1)%3;ApplyDisplaySettings();Persist();Sound("power_select");}
    if(AstralTab(new Rect(788,236,370,44),"VSYNC: "+(Save.vsync?"ON":"OFF"),Save.vsync)){Save.vsync=!Save.vsync;ApplyDisplaySettings();Persist();Sound("power_select");}
    if(AstralTab(new Rect(398,296,170,42),"FOV -",false)){Save.cameraFov=Mathf.Clamp(Save.cameraFov-3f,50f,75f);Persist();Sound("power_select");}
    AstralUI.Card(new Rect(578,296,400,42),false);
    Text(578,303,400,28,$"CAMERA FOV: {Mathf.RoundToInt(Save.cameraFov)}°",AS(smallC,AstralUI.Ivory));
    if(AstralTab(new Rect(988,296,170,42),"FOV +",false)){Save.cameraFov=Mathf.Clamp(Save.cameraFov+3f,50f,75f);Persist();Sound("power_select");}
    if(AstralTab(new Rect(398,352,170,42),"SENS -",false)){Save.cameraSensitivity=Mathf.Clamp(Save.cameraSensitivity-.25f,.5f,2f);Persist();Sound("power_select");}
    AstralUI.Card(new Rect(578,352,400,42),false);
    Text(578,359,400,28,$"CAMERA SENSITIVITY: {Save.cameraSensitivity:0.00}×",AS(smallC,AstralUI.Ivory));
    if(AstralTab(new Rect(988,352,170,42),"SENS +",false)){Save.cameraSensitivity=Mathf.Clamp(Save.cameraSensitivity+.25f,.5f,2f);Persist();Sound("power_select");}
    if(AstralTab(new Rect(398,410,370,44),"FREE MOUSE LOOK: "+(Save.freeMouseLook?"ON":"OFF"),Save.freeMouseLook)){Save.freeMouseLook=!Save.freeMouseLook;Persist();Sound("power_select");}
    AstralUI.Card(new Rect(788,410,370,44),false);
    Text(796,418,354,28,"VIEWPORT: 1280×720 SAFE SCALE",AS(tinyC,AstralUI.Silver));
   }else if(settingsSubTab==2){
    Text(374,198,806,22,$"ACTIVE INPUT: {InputBindings.ActiveDevice.ToString().ToUpper()}  •  CLICK ANY ACTION TO REBIND",AS(tinyC,AstralUI.GoldWarm));
    if(AstralTab(new Rect(398,224,220,38),"RESET KEYS",false)){InputBindings.ResetDefaults(Save);rebindingAction=-1;Persist();Sound("power_select");}
    if(AstralTab(new Rect(634,224,524,38),"CUSTOMIZE TOUCH HUD LAYOUT",showTouchCustomizer)){showTouchCustomizer=true;rebindingAction=-1;Sound("power_select");}
    for(int i=0;i<InputBindings.ActionCount;i++){
     var act=(GameAction)i;
     int col=i/5,row=i%5;
     Rect br=new Rect(398+col*390,274+row*54,370,46);
     string keyStr=rebindingAction==i?"PRESS KEY (ESC CANCEL)...":InputBindings.Prompt(act,Save,InputDeviceKind.Keyboard);
     if(AstralTab(br,$"{InputBindings.ActionLabel(act)}: {keyStr}",rebindingAction==i)){
      rebindingAction=rebindingAction==i?-1:i;
      Sound("power_select");
     }
    }
    Text(398,554,760,24,"Gamepads (Xbox / PlayStation) bind automatically: LB/RB element, R3 lock-on, Back map.",AS(tinyC,AstralUI.Silver));
   }else{
    Text(374,200,806,24,"COLORBLIND PALETTE & COMBAT ACCESSIBILITY",AS(smallC,AstralUI.GoldWarm));
    if(AstralTab(new Rect(398,232,760,44),$"COLORBLIND MODE: {AccessibilityUi.ModeName(Save.colorblindMode)}",Save.colorblindMode>0)){Save.colorblindMode=(Save.colorblindMode+1)%4;Persist();Sound("power_select");}
    for(int el=0;el<3;el++){
     Rect sw=new Rect(398+el*258,284,244,36);
     AstralUI.Card(sw,false);
     Box(new Rect(sw.x+10,sw.y+8,22,20),AccessibilityUi.ElementColor(el));
     Text(sw.x+38,sw.y+6,196,24,AccessibilityUi.ElementLabel(el),AS(tinyC,AstralUI.Ivory,TextAnchor.MiddleLeft));
    }
    if(AstralTab(new Rect(398,334,170,42),"TEXT -",false)){Save.uiTextScale=Mathf.Clamp(Save.uiTextScale-.1f,.9f,1.3f);Persist();Sound("power_select");}
    AstralUI.Card(new Rect(578,334,400,42),false);
    Text(578,341,400,28,$"UI TEXT SCALE: {Mathf.RoundToInt(Save.uiTextScale*100f)}%",AS(smallC,AstralUI.Ivory));
    if(AstralTab(new Rect(988,334,170,42),"TEXT +",false)){Save.uiTextScale=Mathf.Clamp(Save.uiTextScale+.1f,.9f,1.3f);Persist();Sound("power_select");}
    if(AstralTab(new Rect(398,392,370,44),"REDUCED FLASH: "+(Save.reducedFlash?"ON":"OFF"),Save.reducedFlash)){Save.reducedFlash=!Save.reducedFlash;Persist();Sound("power_select");}
    if(AstralTab(new Rect(788,392,370,44),"VISUAL SOUND CUES: "+(Save.visualSoundCues?"ON":"OFF"),Save.visualSoundCues)){Save.visualSoundCues=!Save.visualSoundCues;Persist();Sound("power_select");}
    if(AstralTab(new Rect(398,448,370,44),"AUTO-COMBO HOLD: "+(Save.autoCombo?"ON":"OFF"),Save.autoCombo)){Save.autoCombo=!Save.autoCombo;Persist();Sound("power_select");}
    if(AstralTab(new Rect(788,448,370,44),"PARRY ASSIST: "+(Save.parryAssist?"ON":"OFF"),Save.parryAssist)){Save.parryAssist=!Save.parryAssist;Persist();Sound("power_select");}
   }
  }
 }
}
