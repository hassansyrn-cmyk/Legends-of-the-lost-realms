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
   AstralUI.Board(new Rect(370,232,540,236));
   int c=Mathf.Clamp(chapter,1,Campaign.Chapters);
   Text(390,258,500,24,$"CHAPTER {c:00}",AS(smallC,AstralUI.Cyan));
   Text(390,284,500,56,Titles[c-1],AS(titleC,AstralUI.GoldBright));
   Text(390,340,500,24,Realms[Mathf.Clamp(Campaign.RealmFor(c),0,Realms.Length-1)],AS(tinyC,AstralUI.Silver));
   AstralUI.Rule(new Rect(470,372,340,14));
   Text(390,396,500,26,"Entering the realm...",AS(smallC,AstralUI.Ivory));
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
   var icons=new[]{iconStar,iconCoin,iconGem};var values=new[]{TotalStars().ToString(),Save.coins.ToString(),Save.gems.ToString()};
   for(int i=0;i<3;i++){
    if(icons[i])GUI.DrawTexture(new Rect(x,265,22,22),icons[i],ScaleMode.ScaleToFit);
    Text(x+26,265,58,22,values[i],AS(tinyC,i==2?AstralUI.Cyan:AstralUI.GoldBright,TextAnchor.MiddleLeft));x+=80;
   }
   if(MenuButton(new Rect(800,314,364,58),"CONTINUE JOURNEY",primary:true))RequestChapter(Save.unlocked);
   if(MenuButton(new Rect(800,384,364,50),"REALM ATLAS"))Screen=GameScreen.Map;
   if(MenuButton(new Rect(800,444,364,50),"SANCTUARY"))Screen=GameScreen.Settings;
   if(MenuButton(new Rect(800,504,364,50),"NEW JOURNEY")){Save=new Progress();Save.equippedWeapon=-1;Persist();Sound("upgrade");RequestChapter(1);}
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
   Text(100,74,520,46,"Sanctuary",AS(title,AstralUI.GoldBright,TextAnchor.MiddleLeft));
   AstralCurrency(new Rect(650,78,380,40));
   if(MenuButton(new Rect(1046,78,140,40),"BACK"))Screen=GameScreen.Menu;
   AstralUI.Rule(new Rect(100,126,1080,12));
   string[] tabs={"BLESSINGS","COLLECTIONS","SETTINGS"};
   for(int i=0;i<3;i++)if(AstralTab(new Rect(100,158+i*62,220,50),tabs[i],sanctuaryTab==i)){sanctuaryTab=i;Sound("power_select");}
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
    ("LYRA / WAYFINDER QUEST","The wayfinder's commission",()=>OpenBuild(2)),
   };
   for(int i=0;i<items.Length;i++){
    float x=374+(i%3)*272,y=160+(i/3)*126;Rect r=new Rect(x,y,262,112);
    bool hover=r.Contains(Event.current.mousePosition);AstralUI.Card(r,hover);
    Text(x+14,y+26,234,30,items[i].label,AS(smallC,hover?AstralUI.GoldBright:AstralUI.Ivory));
    Text(x+14,y+62,234,24,items[i].sub,AS(tinyC,AstralUI.Silver));
    if(GUI.Button(r,GUIContent.none,GUIStyle.none)){items[i].open();Sound("power_select");}
   }
  }
  void AstralSettings(){
   Text(374,150,806,26,"GRAPHICS QUALITY",AS(smallC,AstralUI.GoldWarm));
   string[] tiers={"LOW","BALANCED","HIGH","ULTRA"};
   for(int i=0;i<4;i++)if(AstralTab(new Rect(398+i*196,184,180,46),tiers[i],(int)RealmGraphics.Current==i)){Save.graphicsTier=i;Save.postFx=i!=0;RealmGraphics.Apply(i);Persist();Sound("power_select");}
   AstralUI.Rule(new Rect(470,246,612,12));
   Text(374,264,806,26,"AUDIO & FEEL",AS(smallC,AstralUI.GoldWarm));
   if(AstralTab(new Rect(398,298,250,46),"MUSIC: "+(Save.music?"ON":"OFF"),Save.music)){Save.music=!Save.music;Persist();}
   if(AstralTab(new Rect(664,298,250,46),"SOUND: "+(Save.sound?"ON":"OFF"),Save.sound)){Save.sound=!Save.sound;Persist();}
   if(AstralTab(new Rect(930,298,230,46),"HAPTICS: "+(Save.haptics?"ON":"OFF"),Save.haptics)){Save.haptics=!Save.haptics;Persist();}
   if(AstralTab(new Rect(398,356,250,46),"SCREEN SHAKE: "+(Save.shake?"ON":"OFF"),Save.shake)){Save.shake=!Save.shake;Persist();}
   if(AstralTab(new Rect(664,356,250,46),"TARGET LOCK: "+(Save.softLock?"ON":"OFF"),Save.softLock)){Save.softLock=!Save.softLock;Persist();}
   AstralUI.Rule(new Rect(470,418,612,12));
   Text(374,436,806,26,"LANGUAGE",AS(smallC,AstralUI.GoldWarm));
   if(AstralTab(new Rect(530,470,250,46),"English",!GameLanguage.IsArabic)&&GameLanguage.IsArabic){GameLanguage.SetArabic(false);Sound("power_select");}
   if(AstralTab(new Rect(796,470,250,46),"العربية",GameLanguage.IsArabic,LanguageStyle)&&!GameLanguage.IsArabic){GameLanguage.SetArabic(true);Sound("power_select");}
   DeveloperModeButton(new Rect(580,600,412,44));
  }
 }
}
