using UnityEngine;
namespace LostRealms {
 public partial class RealmGame {
  bool showBuild;int buildTab,relicPage,forgePage,forgeWeaponId=-1;
  static readonly string[] BuildTabs={"MASTERY","RELICS","LYRA","FORGE","LOADOUTS"};
  public void OpenBuild(int tab=0){
   if(Screen==GameScreen.Playing)Pause();
   showArsenal=showSkins=showVault=showCodex=showAchievements=false;
   showBuild=true;
   buildTab=Mathf.Clamp(tab,0,4);
   relicPage=0;forgePage=0;
   if(forgeWeaponId<0||Save.weapons==null||!Save.weapons.Contains(forgeWeaponId)){
    forgeWeaponId=Save.equippedWeapon>=0?Save.equippedWeapon:(Save.weapons!=null&&Save.weapons.Count>0?Save.weapons[0]:-1);
   }
  }
  readonly System.Collections.Generic.Dictionary<(int,Color32),GUIStyle> buildTextStyles=new System.Collections.Generic.Dictionary<(int,Color32),GUIStyle>();
  void BuildText(Rect rect,string message,int size=16,Color? color=null){
   Color32 tint=color??new Color(.93f,.9f,.79f);
   if(!buildTextStyles.TryGetValue((size,tint),out var style)){
    style=new GUIStyle(small){fontSize=size,wordWrap=true,alignment=TextAnchor.UpperLeft};
    style.normal.textColor=tint;
    buildTextStyles[(size,tint)]=style;
   }
   GameLanguage.Label(rect,message,style);
  }
  void BuildView(){
   Save.NormalizeBuild();Save.NormalizeForge();
   Panel(170,32,940,656);
   Text(210,48,860,28,"BUILD, FORGE & PRESETS",titleC);
   if(headerOrnament)GUI.DrawTexture(new Rect(440,78,400,12),headerOrnament,ScaleMode.ScaleToFit);
   if(dividerLine)GUI.DrawTexture(new Rect(210,92,860,8),dividerLine,ScaleMode.StretchToFill);
   Text(210,102,860,20,$"Treasury: {Save.coins} Gold  •  {Save.gems} Gems  •  {Save.realmShards} Shards  •  {Save.sovereignEssence}/100 Sovereign Essence",smallC);
   for(int i=0;i<BuildTabs.Length;i++){
    if(MenuButton(new Rect(210+i*174,128,164,38),BuildTabs[i],primary:buildTab==i,smallBtn:true,st:tinyC)){
     buildTab=i;Sound("power_select");
    }
   }

   if(buildTab==0){
    DrawMasteryTab();
   }else if(buildTab==1){
    DrawRelicsTab();
   }else if(buildTab==2){
    DrawLyraTab();
   }else if(buildTab==3){
    DrawForgeTab();
   }else{
    DrawLoadoutsTab();
   }

   if(MenuButton(new Rect(850,624,220,44),"BACK",iconBack,smallBtn:true,st:smallC)){
    showBuild=false;Sound("power_select");
   }
  }

  void DrawMasteryTab(){
   bool unlocked=BuildProgression.MasteryUnlocked(Save);
   int activePath=BuildProgression.Path(CurrentWeapon);
   string tip="Unlock Mastery by finishing Chapter 2. Defeat enemies with any style to earn Mastery XP!";
   for(int p=0;p<4;p++){
    float px=210+p*218;
    int xp=Save.masteryXp[p];
    bool isAct=activePath==p;
    MenuCard(new Rect(px,174,208,442),isAct);
    BuildText(new Rect(px+10,180,188,22),BuildProgression.Paths[p]+(isAct?" [ACTIVE]":""),15,isAct?MenuGold:MenuBlue);
    float pct=Mathf.Clamp01((float)xp/BuildProgression.CapstoneXp);
    Box(new Rect(px+10,204,188,12),new Color(.08f,.11f,.16f,.95f));
    Box(new Rect(px+10,204,188*pct,12),isAct?MenuGold:new Color(.35f,.75f,.95f));
    BuildText(new Rect(px+10,218,188,18),$"XP {xp}/{BuildProgression.CapstoneXp}",12,Color.white);

    // Tier 1
    BuildText(new Rect(px+10,238,188,16),"TIER I (25g swap)",11,new Color(.75f,.82f,.9f));
    for(int c=1;c<=2;c++){
     Rect br=new Rect(px+10,255+(c-1)*32,188,28);
     bool chosen=Save.masteryChoices[p]==c;
     if(br.Contains(Event.current.mousePosition))tip=BuildProgression.Perks[p,c-1]+": "+BuildProgression.Descriptions[p,c-1];
     if(MenuButton(br,BuildProgression.Perks[p,c-1]+(chosen?" *":""),primary:chosen,smallBtn:true,st:tinyC)){
      if(BuildProgression.ChooseTier(Save,p,1,c)){Persist();Sound("upgrade");}else Sound("power_fail");
     }
    }

    // Tier 2
    bool t2Open=unlocked&&xp>=BuildProgression.Tier2Xp;
    BuildText(new Rect(px+10,324,188,16),t2Open?"TIER II (35g swap)":$"TIER II (REQ {BuildProgression.Tier2Xp} XP)",11,t2Open?new Color(.75f,.92f,.78f):new Color(.55f,.58f,.65f));
    for(int c=1;c<=2;c++){
     Rect br=new Rect(px+10,341+(c-1)*32,188,28);
     bool chosen=t2Open&&Save.masteryTier2[p]==c;
     if(br.Contains(Event.current.mousePosition))tip=BuildProgression.Tier2Perks[p,c-1]+": "+BuildProgression.Tier2Desc[p,c-1];
     if(MenuButton(br,BuildProgression.Tier2Perks[p,c-1]+(chosen?" *":""),primary:chosen,smallBtn:true,st:tinyC)){
      if(BuildProgression.ChooseTier(Save,p,2,c)){Persist();if(Player)Player.ApplySkin(CurrentSkin);Sound("upgrade");}else Sound("power_fail");
     }
    }

    // Tier 3
    bool t3Open=unlocked&&xp>=BuildProgression.Tier3Xp;
    BuildText(new Rect(px+10,410,188,16),t3Open?"TIER III (35g swap)":$"TIER III (REQ {BuildProgression.Tier3Xp} XP)",11,t3Open?new Color(.95f,.85f,.55f):new Color(.55f,.58f,.65f));
    for(int c=1;c<=2;c++){
     Rect br=new Rect(px+10,427+(c-1)*32,188,28);
     bool chosen=t3Open&&Save.masteryTier3[p]==c;
     if(br.Contains(Event.current.mousePosition))tip=BuildProgression.Tier3Perks[p,c-1]+": "+BuildProgression.Tier3Desc[p,c-1];
     if(MenuButton(br,BuildProgression.Tier3Perks[p,c-1]+(chosen?" *":""),primary:chosen,smallBtn:true,st:tinyC)){
      if(BuildProgression.ChooseTier(Save,p,3,c)){Persist();if(Player)Player.ApplySkin(CurrentSkin);Sound("upgrade");}else Sound("power_fail");
     }
    }

    // Capstone
    bool capReady=unlocked&&xp>=BuildProgression.CapstoneXp&&Save.masteryChoices[p]>0&&Save.masteryTier2[p]>0&&Save.masteryTier3[p]>0;
    BoxOutline(new Rect(px+8,496,192,110),new Color(.04f,.07f,.11f,.9f),capReady?MenuGold:new Color(.35f,.4f,.5f,.6f),1.2f);
    BuildText(new Rect(px+14,502,180,22),$"CAPSTONE: {BuildProgression.CapstoneNames[p]}",12,capReady?MenuGold:Color.gray);
    BuildText(new Rect(px+14,524,180,78),BuildProgression.CapstoneDesc[p]+(capReady?" [ACTIVE]":$" ({BuildProgression.CapstoneXp} XP + Tiers 1-3)"),12,capReady?Color.white:new Color(.68f,.7f,.76f));
   }
   BuildText(new Rect(210,624,620,44),unlocked?tip:"Complete Chapter 2 to unlock Mastery Paths.",14,MenuGold);
  }

  void DrawRelicsTab(){
   int unlockedSlots=BuildProgression.UnlockedRelicSlots(Save);
   for(int s=0;s<4;s++){
    float sx=210+s*218;
    Rect sr=new Rect(sx,172,208,64);
    bool slotUnlocked=s<unlockedSlots;
    int rid=BuildProgression.GetSlot(Save,s);
    MenuCard(sr,slotUnlocked&&rid>=0);
    if(!slotUnlocked){
     BuildText(new Rect(sx+10,180,188,20),$"SLOT {s+1} (LOCKED)",13,Color.gray);
     BuildText(new Rect(sx+10,202,188,28),s==2?"Clear Chapter 10 to unlock.":"Clear Chapter 20 to unlock.",12,new Color(.65f,.68f,.74f));
    }else if(rid>=0){
     int setId=BuildProgression.SetOf(rid);
     Color sc=setId>=0?BuildProgression.SetColors[setId]:MenuBlue;
     BuildText(new Rect(sx+10,178,136,20),$"SLOT {s+1}: {BuildProgression.RelicNames[rid]}",13,sc);
     BuildText(new Rect(sx+10,200,136,30),BuildProgression.SetNames[setId]+" Set",12,Color.white);
     if(MenuButton(new Rect(sx+148,184,52,36),"CLR",smallBtn:true,st:tinyC)){
      BuildProgression.Equip(Save,-1,s);Persist();if(Player)Player.ApplySkin(CurrentSkin);Sound("power_select");
     }
    }else{
     BuildText(new Rect(sx+10,180,188,20),$"SLOT {s+1}: EMPTY",13,MenuBlue);
     BuildText(new Rect(sx+10,202,188,28),"Assign any unlocked relic below.",12,new Color(.75f,.78f,.84f));
    }
   }

   // Active Aspect Set Bonus bar
   string setSummary="Aspect Sets: ";
   bool anySet=false;
   for(int si=0;si<BuildProgression.SetNames.Length;si++){
    int cnt=BuildProgression.SetCount(Save,si);
    if(cnt>=2){anySet=true;setSummary+=$"{BuildProgression.SetNames[si]} ({cnt}/4)  ";}
   }
   if(!anySet)setSummary+="Equip 2 or 4 matching-aspect relics to trigger Set Bonuses.";
   BuildText(new Rect(210,242,860,24),setSummary,14,anySet?MenuGold:new Color(.75f,.8f,.88f));

   // 20 Relics across 5 pages of 4
   int pages=(BuildProgression.RelicCount+3)/4;
   relicPage=Mathf.Clamp(relicPage,0,pages-1);
   int start=relicPage*4;
   for(int i=0;i<4;i++){
    int id=start+i;
    if(id>=BuildProgression.RelicCount)break;
    float ry=270+i*86;
    bool owned=Save.relics.Contains(id);
    int eqSlot=-1;for(int s=0;s<unlockedSlots;s++)if(BuildProgression.GetSlot(Save,s)==id)eqSlot=s;
    int setId=BuildProgression.SetOf(id);
    MenuCard(new Rect(210,ry,860,78),eqSlot>=0);
    var tex=RelicArt.RelicTexture(id);
    BoxOutline(new Rect(218,ry+7,64,64),new Color(.04f,.07f,.11f,.9f),owned?BuildProgression.SetColors[setId]:Color.gray,1f);
    if(tex)GUI.DrawTexture(new Rect(222,ry+11,56,56),tex,ScaleMode.ScaleToFit);
    BuildText(new Rect(292,ry+8,500,22),$"{BuildProgression.RelicNames[id]}{(BuildProgression.IsAscendedRelic(Save,id)?" ★ ASCENDED":"")}  [{BuildProgression.SetNames[setId]} Aspect]",15,owned?BuildProgression.SetColors[setId]:Color.gray);
    BuildText(new Rect(292,ry+32,450,40),owned?BuildProgression.RelicEffects[id]:("Source: "+BuildProgression.RelicSources[id]),13,owned?Color.white:new Color(.68f,.7f,.76f));
    if(owned){
     if(EndgameSystem.IsAscendedUnlocked(Save)&&!BuildProgression.IsAscendedRelic(Save,id)){
      if(MenuButton(new Rect(748,ry+18,56,42),$"★+{BuildProgression.AscendRelicShardCost}",primary:BuildProgression.CanAscendRelic(Save,id),smallBtn:true,st:tinyC)){
       if(BuildProgression.AscendRelic(Save,id)){Persist();Sound("upgrade");Tell($"Ascended {BuildProgression.RelicNames[id]} (+35% bonus)!",3.5f);}
       else{Sound("power_fail");Tell($"Need {BuildProgression.AscendRelicGoldCost}G + {BuildProgression.AscendRelicShardCost} Shards to Ascend Relic.",3f);}
      }
     }
     for(int s=0;s<unlockedSlots;s++){
      bool inThis=eqSlot==s;
      if(MenuButton(new Rect(812+s*62,ry+18,56,42),inThis?$"ON {s+1}":$"S{s+1}",primary:inThis,smallBtn:true,st:tinyC)){
       BuildProgression.Equip(Save,inThis?-1:id,s);
       Persist();if(Player)Player.ApplySkin(CurrentSkin);Sound("power_select");
      }
     }
    }else{
     BuildText(new Rect(826,ry+26,220,24),"LOCKED",15,Color.gray);
    }
   }
   if(relicPage>0&&MenuButton(new Rect(210,624,150,44),"PREVIOUS",iconBack,smallBtn:true,st:tinyC))relicPage--;
   Text(370,634,180,24,$"PAGE {relicPage+1}/{pages}",smallC);
   if(relicPage<pages-1&&MenuButton(new Rect(560,624,150,44),"NEXT",iconContinue,smallBtn:true,st:tinyC))relicPage++;
  }

  void DrawLyraTab(){
   MenuCard(new Rect(210,180,860,340),Save.wayfinderQuest==5);
   BuildText(new Rect(230,198,820,28),Save.wayfinderQuest==5?"LYRA'S COMMISSION COMPLETE":"WAYFINDER'S LEDGER — ARCHIVIST LYRA",20,MenuGold);
   BuildText(new Rect(230,236,820,86),BuildProgression.QuestObjective(Save),17,Color.white);
   BuildText(new Rect(230,334,820,90),"Chapters across Mosslight Trail (2), Sanctuary Keys (6) and the Oathkeeper's Crypt (off Chapter 3) hold steps of this trail. Completing Lyra's commission awards the Wayfinder Heart and 200 Gold.",15,new Color(.75f,.82f,.9f));
   if(Save.wayfinderQuest==0||Save.wayfinderQuest==4){
    if(MenuButton(new Rect(230,442,360,52),Save.wayfinderQuest==0?"ACCEPT COMMISSION":"CLAIM WAYFINDER HEART + 200G",primary:true,smallBtn:true,st:smallC)){
     if(BuildProgression.QuestAction(this))Sound("upgrade");
    }
   }
  }

  void DrawForgeTab(){
   int count=Save.weapons!=null?Save.weapons.Count:0;
   if(count<=0){
    MenuCard(new Rect(210,180,860,420));
    BuildText(new Rect(240,210,800,60),"Collect any weapon from Chapters, Treasure Caches or the Vault before using the Blacksmith Forge.",18,MenuGold);
    return;
   }
   if(forgeWeaponId<0||!Save.weapons.Contains(forgeWeaponId))forgeWeaponId=Save.weapons[0];
   const int perPage=6;
   int pages=(count+perPage-1)/perPage;
   forgePage=Mathf.Clamp(forgePage,0,pages-1);
   int start=forgePage*perPage;
   for(int i=0;i<perPage;i++){
    int idx=start+i;
    if(idx>=count)break;
    int wid=Save.weapons[idx];
    var w=WeaponCatalog.Get(wid);
    int lv=BlacksmithSystem.GetLevel(Save,w.Id);
    int r=BlacksmithSystem.GetRune(Save,w.Id);
    float ry=174+i*66;
    MenuCard(new Rect(210,ry,450,60),forgeWeaponId==wid);
    var icon=WeaponIcon(w);
    if(icon)GUI.DrawTexture(new Rect(218,ry+6,48,48),icon,ScaleMode.ScaleToFit);
    string rTag=r>=0?$" • {BlacksmithSystem.RuneNames[r]}":"";
    BuildText(new Rect(274,ry+6,290,22),w.Name+(lv>0?$" +{lv}":""),15,forgeWeaponId==wid?MenuGold:Color.white);
    BuildText(new Rect(274,ry+30,290,22),WeaponCatalog.AttackStyle(w).ToUpper()+rTag,12,new Color(.74f,.8f,.88f));
    if(MenuButton(new Rect(570,ry+12,80,36),forgeWeaponId==wid?"OPEN":"VIEW",primary:forgeWeaponId==wid,smallBtn:true,st:tinyC)){
     forgeWeaponId=wid;Sound("power_select");
    }
   }
   if(forgePage>0&&MenuButton(new Rect(210,578,140,40),"PREV",iconBack,smallBtn:true,st:tinyC))forgePage--;
   Text(360,586,150,24,$"PAGE {forgePage+1}/{pages}",smallC);
   if(forgePage<pages-1&&MenuButton(new Rect(520,578,140,40),"NEXT",iconContinue,smallBtn:true,st:tinyC))forgePage++;

   // Inspector
   var cur=WeaponCatalog.Get(forgeWeaponId);
   int curLv=BlacksmithSystem.GetLevel(Save,cur.Id);
   int maxLv=BlacksmithSystem.EffectiveMaxTemper(Save);
   int curRune=BlacksmithSystem.GetRune(Save,cur.Id);
   MenuCard(new Rect(676,174,394,444),true);
   BuildText(new Rect(692,184,362,26),cur.Name+$" +{curLv}/{maxLv}",18,MenuGold);
   float effDmg=cur.Damage*BlacksmithSystem.DamageMult(Save,cur.Id);
   float effReach=cur.Reach*BlacksmithSystem.ReachMult(Save,cur.Id);
   float effPoise=BlacksmithSystem.PoiseMult(Save,cur.Id);
   int effAff=WeaponCatalog.EffectiveAffinity(Save,cur);
   string affStr=effAff==0?"Ember":effAff==1?"Frost":effAff==2?"Gale":"Physical";
   BuildText(new Rect(692,212,362,42),$"DMG x{effDmg:0.00}  •  REACH x{effReach:0.00}  •  POISE x{effPoise:0.00}\nAffinity: {affStr}  •  +{(int)(BlacksmithSystem.DamageMult(Save,cur.Id)*100f-100f)}% Temper Bonus",13,Color.white);

   string temperLabel=curLv>=maxLv?(maxLv==5&&!EndgameSystem.IsAscendedUnlocked(Save)?"MAX +5 (CLEAR CH 25 FOR +10)":$"MASTER MAX (+{maxLv})"):$"TEMPER +{curLv+1} ({BlacksmithSystem.NextGoldCost(Save,cur.Id)}G + {BlacksmithSystem.NextShardCost(Save,cur.Id)} Shards)";
   if(MenuButton(new Rect(692,262,362,46),temperLabel,primary:BlacksmithSystem.CanTemper(Save,cur.Id),smallBtn:true,st:tinyC)){
    if(BlacksmithSystem.Temper(Save,cur.Id)){
     Persist();
     if(Player&&Save.equippedWeapon==(int)cur.Id){var ew=Player.GetComponentInChildren<EquippedWeapon>();if(ew)ew.RefreshAppearance();}
     Sound("upgrade");Tell($"Tempered {cur.Name} to +{BlacksmithSystem.GetLevel(Save,cur.Id)}!",3.5f);
    }else Sound("power_fail");
   }

   BuildText(new Rect(692,318,362,22),$"RUNE INFUSION ({BlacksmithSystem.RuneGoldCost}G + {BlacksmithSystem.RuneShardCost} Shards):",13,MenuBlue);
   for(int r=0;r<BlacksmithSystem.RuneCount;r++){
    float rrY=344+r*52;
    bool active=curRune==r;
    BoxOutline(new Rect(692,rrY,362,46),new Color(.04f,.07f,.11f,.9f),active?MenuGold:new Color(.3f,.42f,.58f,.7f),1f);
    BuildText(new Rect(700,rrY+4,242,18),BlacksmithSystem.RuneNames[r],13,active?MenuGold:Color.white);
    BuildText(new Rect(700,rrY+22,242,22),BlacksmithSystem.RuneEffects[r],11,new Color(.75f,.8f,.88f));
    if(MenuButton(new Rect(950,rrY+6,96,34),active?"REMOVE":"INFUSE",primary:active,smallBtn:true,st:tinyC)){
     if(BlacksmithSystem.SocketRune(Save,cur.Id,active?-1:r)){
      Persist();
      if(Player&&Save.equippedWeapon==(int)cur.Id){var ew=Player.GetComponentInChildren<EquippedWeapon>();if(ew)ew.RefreshAppearance();}
      Sound("upgrade");
     }else Sound("power_fail");
    }
   }
  }

  void DrawLoadoutsTab(){
   string eqWeapon=Save.equippedWeapon>=0?WeaponCatalog.Get(Save.equippedWeapon).Name:"Bare Fists";
   string eqLook=Save.visualSkin>=0?$" (Look: {SkinCatalog.Get(Save.VisualSkinIndex).Name})":"";
   MenuCard(new Rect(210,174,860,72),true);
   BuildText(new Rect(228,182,824,22),"CURRENT BUILD",15,MenuGold);
   BuildText(new Rect(228,202,824,21),$"Weapon: {eqWeapon}  •  Outfit: {CurrentSkin.Name}{eqLook}  •  Relics: {SlotStr(0)} / {SlotStr(1)} / {SlotStr(2)} / {SlotStr(3)}",13,Color.white);
   BuildText(new Rect(228,224,824,18),ReplayTactic(Save,Save.equippedWeapon,Save.relicA,Save.relicB,Save.relicC,Save.relicD),13,MenuBlue);

   for(int i=0;i<3;i++){
    var l=Save.loadouts[i];
    float ly=260+i*116;
    MenuCard(new Rect(210,ly,860,104),l.saved);
    string title=l.saved?(string.IsNullOrEmpty(l.name)?$"LOADOUT {i+1}":l.name):$"LOADOUT {i+1} (EMPTY)";
    BuildText(new Rect(228,ly+10,480,24),title,16,l.saved?MenuGold:Color.gray);
    if(l.saved){
     string wName=l.weapon>=0?WeaponCatalog.Get(l.weapon).Name:"Bare Fists";
     string sName=SkinCatalog.Get(l.skin).Name+(l.visualSkin>=0?$" (Look: {SkinCatalog.Get(l.visualSkin).Name})":"");
     string rText=$"{RelicShort(l.relicA)}, {RelicShort(l.relicB)}, {RelicShort(l.relicC)}, {RelicShort(l.relicD)}";
     BuildText(new Rect(228,ly+35,490,43),$"Weapon: {wName}  •  Outfit: {sName}\nRelics: {rText}",13,Color.white);
     BuildText(new Rect(228,ly+78,490,20),ReplayTactic(Save,l.weapon,l.relicA,l.relicB,l.relicC,l.relicD),12,MenuBlue);
    }else{
     BuildText(new Rect(228,ly+40,490,46),"Save your current weapon, outfit, transmog & relics here for one-tap switching.",13,new Color(.68f,.72f,.8f));
    }
    if(MenuButton(new Rect(736,ly+26,154,50),"SAVE CURRENT",smallBtn:true,st:tinyC)){
     BuildProgression.SaveLoadout(Save,i);Persist();Sound("upgrade");Tell($"Saved Loadout {i+1}!",3f);
    }
    if(l.saved&&MenuButton(new Rect(902,ly+26,154,50),"EQUIP",primary:true,smallBtn:true,st:tinyC)){
     if(BuildProgression.ApplyLoadout(this,i)){Sound("upgrade");Tell($"Equipped Loadout {i+1}!",3f);}else Sound("power_fail");
    }
   }
  }

  internal static string ReplayTactic(Progress save,int weapon,int a,int b,int c,int d){
   bool Equipped(int id)=>save.relics.Contains(id)&&(a==id||b==id||
    (BuildProgression.UnlockedRelicSlots(save)>=3&&c==id)||(BuildProgression.UnlockedRelicSlots(save)>=4&&d==id));
   if(weapon<0)return "Stay close and finish quick combos.";
   var definition=WeaponCatalog.Get(weapon);
   switch(BuildProgression.Path(definition)){
    case 1:return Equipped(1)?"Charge heavy swings to break poise and ignite foes."
     :BuildProgression.HasTierPerk(save,1,2,1,definition)?"Use Mastery-boosted poise damage to break guards.":"Charge heavy swings to break poise.";
    case 2:return "Control distance with the tip of your polearm.";
    case 3:return "Stay close and finish quick combos.";
    default:return Equipped(2)||BuildProgression.Perk(save,0,1,definition)?"Parry and riposte for bonus damage."
     :Equipped(0)?"Perfect parries restore extra Energy.":"Parry the strike, then answer with a riposte.";
   }
  }

  string SlotStr(int slot)=>RelicShort(BuildProgression.GetSlot(Save,slot));
  string RelicShort(int id)=>(id>=0&&id<BuildProgression.RelicCount)?BuildProgression.RelicNames[id]:"—";
 }
}
