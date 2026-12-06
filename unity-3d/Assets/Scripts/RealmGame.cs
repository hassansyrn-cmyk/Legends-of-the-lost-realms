using System;
using System.Collections.Generic;
using UnityEngine;
namespace LostRealms {
 public enum GameScreen { Menu, Map, Playing, Paused, Complete, Defeated, Settings }
[Serializable] public partial class Progress {
   public void NormalizeWeapons(){
    equippedWeapon=Mathf.Clamp(equippedWeapon,-1,WeaponCatalog.MaxId);
    if(weapons==null)weapons=new List<int>();
    if(equippedWeapon>=0&&!weapons.Contains(equippedWeapon))weapons.Add(equippedWeapon);
    for(int i=weapons.Count-1;i>=0;i--)if(weapons[i]<0||weapons[i]>WeaponCatalog.MaxId||weapons.IndexOf(weapons[i])!=i)weapons.RemoveAt(i);
   }
   public void NormalizeSkins(){
    equippedSkin=Mathf.Clamp(equippedSkin,0,SkinCatalog.Count-1);
    if(skins==null)skins=new List<int>();
    if(!skins.Contains(0))skins.Add(0);
    if(!skins.Contains(equippedSkin))skins.Add(equippedSkin);
    for(int i=skins.Count-1;i>=0;i--)if(skins[i]<0||skins[i]>=SkinCatalog.Count||skins.IndexOf(skins[i])!=i)skins.RemoveAt(i);
   }
   public void NormalizeCodex(){Codex.Normalize(this);}
   public int version=2;public int unlocked=1, equippedWeapon=-1, equippedSkin=0, coins, gems, healthRank, powerRank, arsenalRank, aetherRank, moxieRank, tempoRank, windRank, tipsSeen; public int[] stars=new int[Campaign.Chapters]; public float[] best=new float[Campaign.Chapters]; public int graphicsTier=-1;public bool music=true,sound=true,postFx=true,shake=true,haptics=true,softLock=true; public float masterVolume=1f,musicVolume=1f,sfxVolume=1f,ambienceVolume=1f; public bool audioVolumesInit=true; public int[] keyBindings=new int[InputBindings.ActionCount]; public float uiTextScale=1f,touchScale=1f,touchOpacity=1f,cameraFov=58f,cameraSensitivity=1f; public int colorblindMode=0,displayMode=0; public bool reducedFlash=false,autoCombo=false,parryAssist=false,visualSoundCues=true,leftHandedHud=false,vsync=true,freeMouseLook=false,uiPrefsInit=true,supporterPackOwned=false; public float[] touchOffsetX=new float[8],touchOffsetY=new float[8]; public List<int> weapons=new List<int>(); public List<int> skins=new List<int>{0};
   public void NormalizeAudio(){
    if(!audioVolumesInit&&masterVolume==0f&&musicVolume==0f&&sfxVolume==0f&&ambienceVolume==0f){masterVolume=musicVolume=sfxVolume=ambienceVolume=1f;}
    audioVolumesInit=true;
    masterVolume=Mathf.Clamp01(masterVolume);musicVolume=Mathf.Clamp01(musicVolume);sfxVolume=Mathf.Clamp01(sfxVolume);ambienceVolume=Mathf.Clamp01(ambienceVolume);
   }
   public void NormalizeUiAndInput(){
    if(!uiPrefsInit&&uiTextScale==0f&&touchScale==0f&&cameraFov==0f){uiTextScale=1f;touchScale=1f;touchOpacity=1f;cameraFov=58f;cameraSensitivity=1f;vsync=true;visualSoundCues=true;}
    uiPrefsInit=true;
    uiTextScale=Mathf.Clamp(uiTextScale<=0f?1f:uiTextScale,.9f,1.3f);
    colorblindMode=Mathf.Clamp(colorblindMode,0,3);
    touchScale=Mathf.Clamp(touchScale<=0f?1f:touchScale,.8f,1.3f);
    touchOpacity=Mathf.Clamp(touchOpacity<=0f?1f:touchOpacity,.4f,1f);
    cameraFov=Mathf.Clamp(cameraFov<=0f?58f:cameraFov,50f,75f);
    cameraSensitivity=Mathf.Clamp(cameraSensitivity<=0f?1f:cameraSensitivity,.5f,2f);
    displayMode=Mathf.Clamp(displayMode,0,2);
    if(touchOffsetX==null||touchOffsetX.Length!=8)touchOffsetX=new float[8];
    if(touchOffsetY==null||touchOffsetY.Length!=8)touchOffsetY=new float[8];
    InputBindings.EnsureDefaults(this);
   }
   public int[] bestiary=new int[22]; public List<string> achievements=new List<string>(); public int bossKills, lifetimeParries, lifetimeDodges, bestCombo;
  }
 public partial class RealmGame : MonoBehaviour {
  public static RealmGame I; public static bool BootSmokeRequested=>Array.IndexOf(Environment.GetCommandLineArgs(),"-realmBootSmoke")>=0; public static bool Testing=>Array.IndexOf(Environment.GetCommandLineArgs(),"-realmTest")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-menuVisualProbe")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-perfProbe")>=0; public static readonly string[] Titles={"Mosslight Trail","Whispering Falls","Rootbound Ruins","The Elder Grove","Sunscorched Pass","Temple of Keys","Sandstone Colossus","Frostwind Climb","Crystal Hollow","Crown of Winter","Ember Foothills","Brimstone Rampart","Cindervein Gorge","Obsidian Ascent","Emberfall Summit","Cloudbreak Approach","Thunderwatch Ruins","Galeweaver Causeway","Eye of the Tempest","Crown of Stormveil","Starlit Threshold","The Broken Orrery","Moonshard Galleries","Sanctum of Echoes","Heart of the Fracture"};
public static readonly string[] Realms={"VERDANT KINGDOM","BURNING DUNES","FROZEN PEAKS","EMBERFALL","STORMVEIL EXPANSE","ASTRAL RUINS"};
   public static readonly Color[] Accents={new Color(.38f,.95f,.7f),new Color(1,.67f,.28f),new Color(.4f,.83f,1),new Color(1f,.35f,.28f),new Color(.4f,.73f,1f),new Color(.7f,.45f,1f)};
  public GameScreen Screen=GameScreen.Menu; public Progress Save=new Progress(); public Hero Player; public RealmWorld World; public FollowCamera CameraRig;
  public int Level=1, Realm, Coins, Gems, DamageTaken, EarnedStars, Combo, Kills, CoinsTotal, GemsTotal, KillsTotal; public float Elapsed; public Vector3 Checkpoint; public bool CheckpointActive; public string Notice=""; float noticeUntil,comboUntil; public Color Accent=>Accents[Mathf.Clamp(Realm,0,Accents.Length-1)];
  public WeaponDefinition CurrentWeapon=>WeaponCatalog.Get(Save.equippedWeapon);
  public Vector2 MoveInput; public bool JumpPressed,DashPressed,AttackPressed,AttackReleased,CastPressed,ParryPressed,SpellPressed,SpellReleased,GrapplePressed; public bool AttackHeld,SpellHeld,JumpHeld;
  public readonly List<Enemy> Enemies=new List<Enemy>();
  readonly Stack<List<Enemy>> enemySnapshotPool=new Stack<List<Enemy>>();
  public List<Enemy> RentEnemySnapshot(){
   var list=enemySnapshotPool.Count>0?enemySnapshotPool.Pop():new List<Enemy>(Mathf.Max(16,Enemies.Count));
   list.Clear();for(int i=0;i<Enemies.Count;i++)list.Add(Enemies[i]);return list;
  }
  public void ReturnEnemySnapshot(List<Enemy> list){if(list==null)return;list.Clear();enemySnapshotPool.Push(list);}
  public AudioSource Music,Sfx;
  public RealmAudio Audio {get;private set;} public RealmTrials Trial {get;private set;} public ExpansionChapter Adventure {get;private set;} public CampaignPacing Pacing {get;private set;} public StormChapter Storm {get;private set;} public AstralChapter Astral {get;private set;}
   public Transform SceneRoot=>World?World.transform:(Hub?Hub.transform:(Rift?Rift.transform:(Pantheon?Pantheon.transform:transform)));
   WardrobePreview wardrobePreview; int wardrobePreviewSkin=-1;
   Transform worldRoot; GUIStyle title,titleC,label,small,button,center,big,smallC,tinyC,btnText; Texture2D hudPanel; Texture2D pixel,circleFill,circleRing,btnBlade,btnJump,btnDodge,btnPower,btnParry,btnSpell,btnPause,joyBase,joyKnob; static readonly Color MenuGold=new Color(.82f,.65f,.32f), MenuBlue=new Color(.38f,.68f,.94f); Font fantasyHeading,fantasyButton,fantasyBody; Texture2D iconWardrobe,iconAchievements,iconBestiary,iconVault,chestNormal,chestGolden,chestEpic,rewardHalo; Texture2D bgMainMenu,avatarAster,btnPrimaryNorm,btnPrimaryHigh,btnStdNorm,btnStdHigh,btnSecNorm,btnSecHigh,panelLarge,panelMedium,cardUnlocked,cardSelected,cardLocked,cardCompleted,headerOrnament,dividerLine,barFrame,barFill,resourceCapsule,iconArsenal,iconAtlas,iconBack,iconClose,iconCoin,iconGem,iconLock,iconMainMenu,iconNewJourney,iconContinue,iconResume,iconRestart,iconSanctuary,iconStar; readonly TouchRouter touch=new TouchRouter(); float yawInput,hitStopUntil,bossIntroUntil,heartbeatNext;bool showArsenal,showSkins,showCodex,showAchievements,showVault,confirmNewJourney,elementWheelOpen,showTouchCustomizer;int atlasPage;int arsenalPage,skinPage,codexPage,codexTab,achievementsPage,arsenalStyleFilter,arsenalSortMode,settingsSubTab,rebindingAction=-1,hudDragIndex=-1;Vector2 arsenalScroll,wardrobeDragStart,hudDragStart;GameScreen arsenalReturn=GameScreen.Settings,skinReturn=GameScreen.Settings,codexReturn=GameScreen.Settings,achievementsReturn=GameScreen.Settings,vaultReturn=GameScreen.Settings;enum VaultState{Browse,Opening,Revealed};VaultState vaultState=VaultState.Browse;ChestType openingChestType=ChestType.Normal;float vaultAnimTimer=0f,rewardRevealStarted=-100f;ChestReward currentChestReward=null;bool showDropRates=false;readonly System.Collections.Generic.Dictionary<string,Texture2D> iconCache=new System.Collections.Generic.Dictionary<string,Texture2D>();
  public static readonly Color[] ElementColors={new Color(1f,.45f,.1f),new Color(.2f,.85f,1f),new Color(.2f,1f,.55f)};
  static readonly string[] PowerNames={"EMBER [FIRE]","FROST [ICE]","GALE [WIND]"};
  static readonly Color[] PowerCols={new Color(1f,.22f,.18f),new Color(.2f,.85f,1f),new Color(.2f,1f,.55f)};
  static readonly string[] WardNames={"EMBER","FROST","GALE"};
  static readonly string[] ArsenalFilterLabels={"ALL","SLASH","CHOP","SPEAR","FISTS"};
  static readonly string[] ArsenalFilterKeys={"","slash","chop","spear","unarmed"};
  static readonly string[] ArsenalSortLabels={"SORT: COLLECTED","SORT: DAMAGE","SORT: REACH","SORT: SPEED"};
  readonly Texture2D[] journeyIcons=new Texture2D[3];
  readonly string[] journeyValues=new string[3];
  static int debugTurretCycle;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot(){
   var existing=FindObjectsByType<RealmGame>(FindObjectsSortMode.None);
   if(existing.Length==0){new GameObject("Lost Realms 3D").AddComponent<RealmGame>();return;}
   // Never allow two game instances (two cameras/listeners/OnGUI = dead menus).
   for(int i=1;i<existing.Length;i++)if(existing[i])Destroy(existing[i].gameObject);
  }
  void Awake(){ I=this;useGUILayout=false;/*IMGUI HUD uses no GUILayout: skip the Layout pass*/GameLanguage.Initialize();Pacing=gameObject.AddComponent<CampaignPacing>(); Application.targetFrameRate=60; Time.fixedDeltaTime=1f/60f;
   if(Application.isMobilePlatform){UnityEngine.Screen.autorotateToLandscapeLeft=true;UnityEngine.Screen.autorotateToLandscapeRight=true;UnityEngine.Screen.orientation=ScreenOrientation.AutoRotation;}else{UnityEngine.Screen.orientation=ScreenOrientation.LandscapeLeft;}
   ActiveSaveSlot=AtomicSaveStore.ActiveSlot;
   try{
    if(!Testing){
     if(AtomicSaveStore.TryLoad(ActiveSaveSlot,out string slotJson,out _)){
      Save=JsonUtility.FromJson<Progress>(slotJson)??new Progress();
     }else if(ActiveSaveSlot==0&&PlayerPrefs.HasKey("LostRealms3D.v2")){
      Save=JsonUtility.FromJson<Progress>(PlayerPrefs.GetString("LostRealms3D.v2"))??new Progress();
      AtomicSaveStore.Save(0,JsonUtility.ToJson(Save));
     }else if(ActiveSaveSlot==0&&PlayerPrefs.HasKey("LostRealms3D.v1")){
      Save=JsonUtility.FromJson<Progress>(PlayerPrefs.GetString("LostRealms3D.v1"))??new Progress();Save.version=2;Persist();
     }
    }
   }catch{Save=new Progress();}
    Campaign.Normalize(Save);Save.equippedWeapon=Mathf.Clamp(Save.equippedWeapon,-1,WeaponCatalog.MaxId);
    // Collected-weapons inventory: init for old saves, grandfather the
    // currently equipped blade, drop dupes and out-of-range ids.
    Save.NormalizeWeapons();
    Save.NormalizeSkins();
    Save.NormalizeCodex();
    Save.NormalizeBuild();
    Save.NormalizeForge();
    Save.NormalizeAudio();
    Save.NormalizeUiAndInput();
    Save.NormalizeEndgame();
    if(!Testing&&PlatformServices.Store.IsOwned(LocalStoreService.SupporterSku))Save.supporterPackOwned=true;
    ApplyDisplaySettings();
    ApplyTouchCustomization();
    ResponsiveUi.Ensure();
    Save.healthRank=Mathf.Clamp(Save.healthRank,0,3);Save.powerRank=Mathf.Clamp(Save.powerRank,0,3);Save.arsenalRank=Mathf.Clamp(Save.arsenalRank,0,3);
    Save.aetherRank=Mathf.Clamp(Save.aetherRank,0,3);Save.moxieRank=Mathf.Clamp(Save.moxieRank,0,3);Save.tempoRank=Mathf.Clamp(Save.tempoRank,0,3);Save.windRank=Mathf.Clamp(Save.windRank,0,3);
   Music=gameObject.AddComponent<AudioSource>(); Music.loop=true; Music.volume=.24f; Sfx=gameObject.AddComponent<AudioSource>(); Sfx.volume=.7f;
   Audio=gameObject.AddComponent<RealmAudio>();Audio.Initialize(this);gameObject.AddComponent<RealmTutorial>();
   var cam=new GameObject("Adventure Camera").AddComponent<Camera>(); cam.tag="MainCamera"; cam.gameObject.AddComponent<AudioListener>(); cam.nearClipPlane=.25f; cam.farClipPlane=320; cam.fieldOfView=58; cam.gameObject.AddComponent<RealmPostFx>(); CameraRig=cam.gameObject.AddComponent<FollowCamera>();
   // Exactly one audio listener: silence any stray scene camera/listener so the
   // console spam and doubled audio cannot happen.
   foreach(var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))if(listener&&listener.gameObject!=cam.gameObject)listener.enabled=false;
   RealmGraphics.Apply(Save.graphicsTier);StartCoroutine(RealmWarmup.Run());
   // Headless tests & boot smoke load Chapter 1 immediately; real players boot
   // straight to the Title Screen (<2s) and stream the chosen chapter on demand.
   if(Testing||BootSmokeRequested){
    try{LoadLevel(1);}catch(System.Exception e){Debug.LogError("STARTUP_LOAD_FAILED "+e);}
   }
   Screen=GameScreen.Menu; Tell("The Heart of Realms is waiting.",4);
  }
  public bool IsLoadingChapter {get;private set;}
  public float LoadingProgress {get;private set;}
  public string LoadingStage {get;private set;}="";
  public string LoadingTip {get;private set;}="";
  public int ActiveSaveSlot {get;private set;}
  int loadingTargetChapter;
  static readonly string[] LoadingTips={
   "Parry strikes just before impact to stagger enemies for an Execution.",
   "Ember + Frost triggers MELT for massive burst damage.",
   "Break enemy poise bars to trigger high-damage finisher blows.",
   "Draft Rift Boons in the Fractured Spire to multiply elemental builds.",
   "Ascended Relics and +10 Master Tempering unlock after Chapter 25."
  };
  public void SwitchSaveSlot(int slot){
   Persist();
   slot=Mathf.Clamp(slot,0,AtomicSaveStore.SlotCount-1);
   AtomicSaveStore.ActiveSlot=slot;
   ActiveSaveSlot=slot;
   if(AtomicSaveStore.TryLoad(slot,out string json,out _))Save=JsonUtility.FromJson<Progress>(json)??new Progress();
   else Save=new Progress();
   Campaign.Normalize(Save);Save.NormalizeWeapons();Save.NormalizeSkins();Save.NormalizeCodex();
   Save.NormalizeBuild();Save.NormalizeForge();Save.NormalizeAudio();Save.NormalizeUiAndInput();Save.NormalizeEndgame();
   if(!Testing&&PlatformServices.Store.IsOwned(LocalStoreService.SupporterSku))Save.supporterPackOwned=true;
   ApplyDisplaySettings();ApplyTouchCustomization();RealmGraphics.Apply(Save.graphicsTier);
   RealmEventBus.Publish(new SaveSlotChangedEvent(slot));
  }
  public void Persist(){
   if(Testing||DeveloperMode)return;
   string json=JsonUtility.ToJson(Save);
   AtomicSaveStore.Save(ActiveSaveSlot,json);
   PlatformServices.CloudSave.Upload(ActiveSaveSlot,json);
   if(ActiveSaveSlot==0){PlayerPrefs.SetString("LostRealms3D.v2",json);PlayerPrefs.Save();}
  }
  public string ChapterLoadError {get;private set;}
  int requestedChapter;string chapterLoadStage;
  public void RequestChapter(int id){
   if(requestedChapter>0||IsLoadingChapter)return;
   int target=Mathf.Clamp(id,1,Campaign.Chapters);
   if(Testing){requestedChapter=target;return;}
   StartCoroutine(LoadLevelAsync(target));
  }
  public System.Collections.IEnumerator LoadLevelAsync(int id){
   if(IsLoadingChapter)yield break;
   int target=Mathf.Clamp(id,1,Campaign.Chapters);
   IsLoadingChapter=true;loadingTargetChapter=target;
   LoadingProgress=0.12f;LoadingStage="Preparing realm pack...";
   LoadingTip=LoadingTips[target%LoadingTips.Length];
   yield return null;
   int nextRealm=Campaign.RealmFor(target);
   AssetDeliveryManifest.UnloadUnusedRealmPacks(nextRealm);
   yield return AssetDeliveryManifest.MountRealmPackAsync(nextRealm);
   LoadingProgress=0.45f;LoadingStage="Generating realm geometry & islands...";
   yield return null;
   float t0=Time.realtimeSinceStartup;
   LoadLevel(target);
   LoadingProgress=0.88f;LoadingStage="Awakening Aster & guardians...";
   yield return null;
   LoadingProgress=1.0f;LoadingStage="Ready";
   IsLoadingChapter=false;loadingTargetChapter=0;
   RealmEventBus.Publish(new ChapterLoadedEvent(Level,Realm,Time.realtimeSinceStartup-t0));
  }
  public void LoadLevel(int id){
   ChapterLoadError=null;requestedChapter=0;chapterLoadStage="starting";
   try{LoadLevelCore(id);RealmVeil.Reveal(.06f,.55f);}
   catch(Exception e){
    string report="CHAPTER_LOAD_FAILED chapter="+id+" stage="+chapterLoadStage+"\n"+e;
    Debug.LogError(report);
    if(!Testing)try{System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath,"chapter-load-error.txt"),report);}catch(Exception logError){Debug.LogWarning("Could not save chapter load report: "+logError.Message);}
    if(worldRoot){worldRoot.gameObject.SetActive(false);Destroy(worldRoot.gameObject);}worldRoot=null;
    World=null;Player=null;Trial=null;Adventure=null;Storm=null;Astral=null;Crypt=null;Enemies.Clear();
    if(CameraRig)CameraRig.Target=null;
    Time.timeScale=1;touch.Reset();Screen=GameScreen.Menu;
    ChapterLoadError="Chapter "+id+" could not be opened ("+chapterLoadStage+"). Please retry.";
   }
  }
  // Runtime materials/meshes made by a chapter (renderer.material copies, procedural
  // meshes) are not freed when its root is destroyed; without this they piled up
  // across chapters (277 -> 1731 live materials over a 12-chapter census).
  System.Collections.IEnumerator ReleaseOldChapter(){yield return null;yield return Resources.UnloadUnusedAssets();}
  void LoadLevelCore(int id){
   EnsureDeveloperUnlocks();
   ExitEndgameModes();
   if(Hub){Destroy(Hub.gameObject);Hub=null;}
   CleanupEpilogueStage();
   DialogueCard.Dismiss();
   ResetVerdantJourney();
   if(Pacing)Pacing.Close("restarted");
   showBuild=false;showEndgame=false;showArsenal=false;arsenalPage=0;showCodex=false;showAchievements=false;showVault=false;elementWheelOpen=false;fieldMap=false;showTouchCustomizer=false;rebindingAction=-1;
   if(Audio)Audio.ClearRunSounds();
   TrapArt.Clear();
   CombatStyle.ResetRun();SoftLock.ClearHardLock();
   showEnding=false;Time.timeScale=1; touch.Reset(); if(worldRoot){worldRoot.gameObject.SetActive(false);Destroy(worldRoot.gameObject);if(isActiveAndEnabled)StartCoroutine(ReleaseOldChapter());} Enemies.Clear(); Level=Mathf.Clamp(id,1,Campaign.Chapters); Realm=Campaign.RealmFor(Level); Coins=Gems=DamageTaken=EarnedStars=0; Kills=CoinsTotal=GemsTotal=KillsTotal=0; Elapsed=0; CheckpointActive=false;Combo=0;comboUntil=0;
   chapterLoadStage="world";
   worldRoot=new GameObject("Realm "+Level+" - "+Titles[Level-1]).transform; World=worldRoot.gameObject.AddComponent<RealmWorld>();World.Build(Level,Realm);
   chapterLoadStage="trials";
   Trial=RealmTrials.Build(World,Level);
   chapterLoadStage="objectives";
   Adventure=ExpansionChapter.Build(World,Level); Storm=Level>=16&&Level<=20?World.GetComponent<StormChapter>():null;Astral=Level>=21?World.GetComponent<AstralChapter>():null;
   chapterLoadStage="crypt";
   Crypt=DungeonAdventure.Build(this);
   chapterLoadStage="puzzles";
   RealmPuzzles.Build(World,Level);
   chapterLoadStage="Aster";
   var hero=new GameObject("Aster"); hero.transform.SetParent(worldRoot); hero.transform.position=World.Spawn; Player=hero.AddComponent<Hero>(); Checkpoint=World.Spawn;
   if(!Player.Controller||!Player.Visual)throw new InvalidOperationException("Aster could not be initialized.");
   chapterLoadStage="camera";
   // Restore the camera only after the newly-created Hero Awake path completes.
   CameraRig.Target=Player.transform;
   CameraRig.Snap();
   BindHeartwoodEncounter();
   BindEncounterPilot();
   if(World.IsBoss&&Level!=4){
    CameraRig.ZoomBias=-1.3f;
    var firstBoss=Enemies.Find(x=>x&&x.Boss&&x.Health>0);
    if(firstBoss)CameraRig.PlayCinematic(firstBoss.transform,2.8f);
   }
   bossIntroUntil=World.IsBoss&&Level!=4?Time.unscaledTime+4.4f:0f;
    string stageTrack=Realm==5?(World.IsBoss?"astral_guardian_theme":"astral_theme"):Realm==4?(World.IsBoss?"storm_guardian_theme":"stormveil_theme"):World.IsBoss?"boss_battle_theme":Realm==0?"verdant_theme":Realm==1?"desert_exploration_theme":Realm==2?"frozen_exploration_theme":"emberfall_exploration_theme";SetMusic(stageTrack);
    Screen=GameScreen.Playing; Pacing.Begin();
    if(VerdantGuidanceActive)noticeUntil=0;
    else Tell(Astral?Astral.Objective:Storm?Storm.Objective:Adventure?Adventure.Objective:Level==1?"WASD / left stick to move. Jump twice to reach the next island.":World.IsBoss?"Break the guardian's corruption. Dodge red warnings, strike during recovery.":Titles[Level-1]+"  /  Follow the golden trail to the realm gate.",6);
    var bp=ChapterBlueprints.Get(Level);
    if(Level!=4&&!string.IsNullOrEmpty(bp.IntroLine))DialogueCard.Show(bp.IntroSpeaker,bp.IntroLine,Titles[Level-1],5.5f);
    if(World.IsBoss&&Level!=4&&!string.IsNullOrEmpty(bp.BossLine))Tell(bp.BossLine,6f);
  }
  void Update(){
   // Build the chapter after the menu event has finished, outside the IMGUI touch callback.
   // Show the Astral loading card for two frames first, so the synchronous build freezes behind it.
   if(requestedChapter>0){if(AstralUI.Ready&&!Testing&&++loadingFrames<3)return;loadingFrames=0;int chapter=requestedChapter;requestedChapter=0;LoadLevel(chapter);return;}
   if(wardrobePreview&&(!showSkins||showVault||(Screen!=GameScreen.Settings&&Screen!=GameScreen.Paused))){Destroy(wardrobePreview);wardrobePreview=null;wardrobePreviewSkin=-1;}

   JumpPressed=DashPressed=AttackPressed=AttackReleased=CastPressed=ParryPressed=SpellPressed=SpellReleased=GrapplePressed=false; MoveInput=Vector2.zero; yawInput=0;
   if(hitStopUntil>0f&&Time.unscaledTime>=hitStopUntil){hitStopUntil=0f;Time.timeScale=1f;}
   RewardedAdManager.Update(Time.unscaledDeltaTime);
   if(vaultState==VaultState.Opening){
    vaultAnimTimer+=Time.unscaledDeltaTime;
    if(vaultAnimTimer>=0.7f){
     vaultState=VaultState.Revealed;
     rewardRevealStarted=Time.unscaledTime;
     Sound(currentChestReward!=null&&currentChestReward.Rarity>=RewardRarity.Epic?"level_clear":"upgrade");
     if(CameraRig)CameraRig.Shake=currentChestReward!=null&&currentChestReward.Rarity>=RewardRarity.Epic?.35f:.15f;
    }
   }
   if(!I||!Player)return;
   if(rebindingAction>=0){
    KeyCode k=InputBindings.PollAnyKeyDown();
    if(Input.GetKeyDown(KeyCode.Escape)){rebindingAction=-1;}
    else if(k!=KeyCode.None){InputBindings.Rebind(Save,(GameAction)rebindingAction,k);rebindingAction=-1;Persist();Sound("power_select");}
   }
   if(Application.isEditor&&Input.GetKey(KeyCode.LeftControl)){
    if(Input.GetKeyDown(KeyCode.Alpha1))LoadLevel(1);
    else if(Input.GetKeyDown(KeyCode.Alpha2))LoadLevel(2);
    else if(Input.GetKeyDown(KeyCode.Alpha5))LoadLevel(5);
    else if(Input.GetKeyDown(KeyCode.Alpha8))LoadLevel(8);
    else if(Input.GetKeyDown(KeyCode.Alpha0)||Input.GetKeyDown(KeyCode.Minus))LoadLevel(12);
    else if(Input.GetKeyDown(KeyCode.T)&&Player!=null){
     Vector3 tpos=Player.transform.position+Player.transform.forward*3.5f;
     var tk=(DartTurret.TurretKind)(debugTurretCycle++%3);
     DartTurret.Place(World?World.transform:transform,tpos,Accent,Color.gray,tk);
     Tell("Spawned "+tk+" Turret ahead! [T cycles: Stone -> Dragon -> Lion]",3);
    }
   }
   if(Input.GetKeyDown(KeyCode.Escape)){if(showTouchCustomizer)showTouchCustomizer=false;else if(rebindingAction>=0)rebindingAction=-1;else if(showDeveloperPrompt)CloseDeveloperPrompt();else if(confirmNewJourney)confirmNewJourney=false;else if(showEnding){showEnding=false;Screen=GameScreen.Map;}else if(RewardedAdManager.IsShowing)RewardedAdManager.Close();else if(showEndgame)showEndgame=false;else if(showBuild)showBuild=false;else if(showVault)showVault=false;else if(showSkins)showSkins=false;else if(showArsenal)showArsenal=false;else if(showCodex)showCodex=false;else if(showAchievements)showAchievements=false;else if(Screen==GameScreen.Playing)Pause();else if(Screen==GameScreen.Paused)Resume();else Screen=GameScreen.Menu;}
    if(Screen==GameScreen.Menu||Screen==GameScreen.Map)SetMusic("verdant_theme");
    else if(Screen==GameScreen.Settings)SetMusic("frozen_exploration_theme");
    else if(Screen==GameScreen.Playing){
     string stageTrack=Realm==5?(World&&World.IsBoss?"astral_guardian_theme":"astral_theme"):Realm==4?(World&&World.IsBoss?"storm_guardian_theme":"stormveil_theme"):(World&&World.IsBoss)?"boss_battle_theme":Realm==0?"verdant_theme":Realm==1?"desert_exploration_theme":Realm==2?"frozen_exploration_theme":"emberfall_exploration_theme";
     SetMusic(stageTrack);
    }
    bool playingFreeLook=Screen==GameScreen.Playing&&!Testing&&!Application.isMobilePlatform&&Save!=null&&Save.freeMouseLook&&!fieldMap&&!showTouchCustomizer&&!elementWheelOpen;
    if(!Testing&&!Application.isMobilePlatform){
     Cursor.lockState=playingFreeLook?CursorLockMode.Locked:CursorLockMode.None;
     Cursor.visible=!playingFreeLook;
    }
    if(Screen!=GameScreen.Playing){AttackHeld=false;touch.Reset();return;} Elapsed+=Time.deltaTime; CombatStyle.Tick(Time.deltaTime); if(comboUntil>0f&&Elapsed>=comboUntil){Combo=0;comboUntil=0;}
    UpdateVerdantLanding();
    InputBindings.SampleGameplayInput(this,out Vector2 kbPadMove,out float padYaw,out float padPitch,
     out bool jumpDown,out bool jumpHeld,out bool dashDown,out bool atkDown,out bool atkUp,out bool atkHeld,
     out bool pwrDown,out bool parryDown,out bool spellDown,out bool spellUp,out bool spellHeld,
     out bool grappleDown,out bool cycleElemDown,out bool lockDown,out bool mapDown);
    MoveInput=kbPadMove;JumpPressed=jumpDown;JumpHeld=jumpHeld;DashPressed=dashDown;AttackPressed=atkDown;AttackReleased=atkUp;AttackHeld=atkHeld;CastPressed=pwrDown;ParryPressed=parryDown;SpellPressed=spellDown;SpellReleased=spellUp;SpellHeld=spellHeld;GrapplePressed=grappleDown;
    if(cycleElemDown){Player.Power=(Player.Power+1)%3;Sound("power_select");}
    if(!Input.GetKey(KeyCode.LeftControl)){
     if(Input.GetKeyDown(KeyCode.Alpha1)){Player.Power=0;elementWheelOpen=false;Sound("power_select");}
     else if(Input.GetKeyDown(KeyCode.Alpha2)){Player.Power=1;elementWheelOpen=false;Sound("power_select");}
     else if(Input.GetKeyDown(KeyCode.Alpha3)){Player.Power=2;elementWheelOpen=false;Sound("power_select");}
    }
    if(lockDown)SoftLock.ToggleHardLock();
    if(mapDown&&World)fieldMap=!fieldMap;
    if(SoftLock.HardLocked){
     if(Input.GetKeyDown(KeyCode.E))SoftLock.CycleHardLock(1);
     else if(Mathf.Abs(Input.mouseScrollDelta.y)>.05f)SoftLock.CycleHardLock(Input.mouseScrollDelta.y>0?-1:1);
    }
    if(Input.GetKeyDown(KeyCode.C))CameraRig.ResetBehindPlayer();
    float sens=Save!=null?Mathf.Clamp(Save.cameraSensitivity,.5f,2f):1f;
    yawInput+=padYaw*sens;CameraRig.PitchInput+=padPitch*sens;
   if(Input.touchCount==0&&(Input.GetMouseButton(1)||playingFreeLook)){yawInput+=Input.GetAxis("Mouse X")*3f*sens;CameraRig.PitchInput+=-Input.GetAxis("Mouse Y")*2.2f*sens;}
   touch.BeginFrame();
   touch.GrappleVisible=Player.HasGrappleTarget;
   float vScale=ResponsiveUi.Scale;
   if(Input.touchCount>0){
    foreach(var t in Input.touches){
     Vector2 vp=ResponsiveUi.ScreenToVirtual(new Vector2(t.position.x,UnityEngine.Screen.height-t.position.y));
     Vector2 vDelta=t.deltaPosition/Mathf.Max(.01f,vScale);
     touch.Sample(t.fingerId,vp,vDelta,t.phase);
    }
   }else if(Application.isEditor&&!showTouchCustomizer){
    Vector2 mp=ResponsiveUi.ScreenToVirtual(new Vector2(Input.mousePosition.x,UnityEngine.Screen.height-Input.mousePosition.y));
    bool inControl=TouchRouter.LeftHanded?(mp.x>860f&&mp.y>380f):(mp.x<420f&&mp.y>380f);
    if(!inControl){for(int i=0;i<8;i++)if((i!=6||touch.GrappleVisible)&&TouchRouter.ActionRect(i).Contains(mp)){inControl=true;break;}}
    if(inControl){
     if(Input.GetMouseButtonDown(0))touch.Sample(-1,mp,Vector2.zero,TouchPhase.Began);
     else if(Input.GetMouseButton(0))touch.Sample(-1,mp,Vector2.zero,TouchPhase.Moved);
     else if(Input.GetMouseButtonUp(0))touch.Sample(-1,mp,Vector2.zero,TouchPhase.Ended);
     else touch.Reset();
    }else touch.Reset();
   }else touch.Reset();
   if(Input.touchCount>0||Input.GetMouseButton(0)||Input.anyKey)GlassHud.NoteUse();GlassHud.Tick(this);
   MoveInput+=touch.Move;JumpPressed|=touch.Jump;DashPressed|=touch.Dodge;CastPressed|=touch.Power;
   AttackPressed|=touch.BladePressed;AttackReleased|=touch.BladeReleased;AttackHeld|=touch.BladeHeld;ParryPressed|=touch.Parry;SpellPressed|=touch.Spell;SpellReleased|=touch.SpellReleased;SpellHeld|=touch.SpellHeld;GrapplePressed|=touch.Grapple;if(touch.LockPressed)SoftLock.ToggleHardLock();yawInput+=touch.Yaw*sens;CameraRig.PitchInput+=touch.Pitch*sens;
   MoveInput=Vector2.ClampMagnitude(MoveInput,1); CameraRig.Yaw+=yawInput;
   UpdateHeartwoodEncounter();
   UpdateEncounterPilot();
  }
  public void ApplyDisplaySettings(){
   if(Save==null)return;
   QualitySettings.vSyncCount=Save.vsync?1:0;
   if(!Testing&&!Application.isMobilePlatform){
    UnityEngine.Screen.fullScreenMode=Save.displayMode==1?FullScreenMode.ExclusiveFullScreen:Save.displayMode==2?FullScreenMode.Windowed:FullScreenMode.FullScreenWindow;
   }
  }
  public void ApplyTouchCustomization(){
   if(Save==null)return;
   TouchRouter.Configure(Save.touchScale,Save.leftHandedHud,Save.touchOffsetX,Save.touchOffsetY);
   GlassHud.CustomOpacity=Save.touchOpacity;
  }
  public void Pause(){Screen=GameScreen.Paused;Audio.Suspend(true);touch.Reset();}
  public void Resume(){showBuild=false;showSkins=false;showArsenal=false;showCodex=false;showAchievements=false;showVault=false;Screen=GameScreen.Playing;Audio.Suspend(false);}
  void SetMusic(string key){
   if(Audio)Audio.SetTrack(key);
  }
  void OnApplicationPause(bool paused){if(paused&&Screen==GameScreen.Playing)Pause();Persist();}
  void OnApplicationFocus(bool focused){if(!focused&&Screen==GameScreen.Playing)Pause();if(!focused)Persist();}
  public bool NoticeActive=>Time.unscaledTime<noticeUntil;
  public void Tell(string message,float seconds=3){Notice=message;noticeUntil=Time.unscaledTime+seconds;}
   public void ComboHit(){Combo++;comboUntil=Elapsed+1.1f;if(Save!=null)Save.bestCombo=Mathf.Max(Save.bestCombo,Combo);}
  public void Sound(string name){if(Audio)Audio.Play(name);}
  public void Sound(string name,float pitchMul){if(Audio)Audio.Play(name,1f,pitchMul);}
  static float NextVolumeStep(float v){return v>=.95f?.75f:v>=.7f?.5f:v>=.45f?.25f:v>=.2f?0f:1f;}
  // Short vibration tick on key feedback moments (parry, perfect dodge).
  // Mobile only, and gated by the Sanctuary HAPTICS toggle.
  public void Haptic(){
#if UNITY_ANDROID || UNITY_IOS
   if(Save.haptics&&Application.isMobilePlatform)Handheld.Vibrate();
#endif
  }
   public void TrapSound(string name,Vector3 position,float minDistance=3f,float maxDistance=15f,float volumeMul=1f){
    if(Audio)Audio.PlaySpatial(name,position,minDistance,maxDistance,volumeMul);
   }
  // A very short screen-wide time dip for perfect defense and counters. Physics
  // runs on the constant fixed step, so this slows the pacing, never the step.
  public void HitStop(float seconds,float scale=.12f){seconds=Mathf.Min(seconds,.05f);if(seconds<=0f)return;Time.timeScale=Mathf.Min(Time.timeScale,scale);float until=Time.unscaledTime+seconds;if(until>hitStopUntil)hitStopUntil=until;}
  // Last-kill slow motion (CombatVfx): same restore path as HitStop, longer cap.
  public void SlowMo(float seconds,float scale){if(Screen!=GameScreen.Playing)return;seconds=Mathf.Clamp(seconds,0f,.4f);Time.timeScale=Mathf.Min(Time.timeScale,scale);float until=Time.unscaledTime+seconds;if(until>hitStopUntil)hitStopUntil=until;}
  public void HitStopFeel(float seconds,float scale=.12f){seconds=Mathf.Clamp(seconds,0f,.14f);if(seconds<=0f)return;Time.timeScale=Mathf.Min(Time.timeScale,scale);float until=Time.unscaledTime+seconds;if(until>hitStopUntil)hitStopUntil=until;}
  public void TriggerTip(int bitMask,string message,float duration=4.5f){if(Save==null||(Save.tipsSeen&bitMask)!=0)return;Save.tipsSeen|=bitMask;Persist();Tell(message,duration);}
   public void Collect(bool gem){if(gem)Gems++;else Coins++;Sound(gem?"gem":"coin");}
   // Chapter completion: average of coins/gems/foes percentages (each
   // clamped; empty categories count as complete). Stars: 60/80/95%.
   public static float CompletionFor(int coins,int coinsTotal,int gems,int gemsTotal,int kills,int killsTotal){
    float c=coinsTotal>0?Mathf.Clamp01((float)coins/coinsTotal):1f;
    float g=gemsTotal>0?Mathf.Clamp01((float)gems/gemsTotal):1f;
    float k=killsTotal>0?Mathf.Clamp01((float)kills/killsTotal):1f;
    return (c+g+k)/3f;
   }
   public static int StarsFor(float completion)=>completion>=.95f?3:completion>=.8f?2:completion>=.6f?1:0;
   public float Completion()=>CompletionFor(Coins,CoinsTotal,Gems,GemsTotal,Kills,KillsTotal);
   public int GateStars()=>(Astral&&Astral.Ready)||(Storm&&Storm.Ready)||(Adventure&&Adventure.Ready)?Mathf.Max(1,StarsFor(Completion())):StarsFor(Completion());
   public bool GateOpen()=>Astral?Astral.Ready:Storm?Storm.Ready:Adventure?Adventure.Ready:Completion()>=.6f;
   public string GateSealedText(){
    if(Astral)return Astral.Objective;
    if(Storm)return Storm.Objective;
   if(TryBrimstoneRampart(out _))return "Gate sealed. Find the marked rampart on the map.";
    if(Adventure)return Adventure.SealText;
    float c=CoinsTotal>0?(float)Coins/CoinsTotal:1f,g=GemsTotal>0?(float)Gems/GemsTotal:1f,k=KillsTotal>0?(float)Kills/KillsTotal:1f;
    return $"Realm gate sealed — completion {(int)(Completion()*100f)}% (need 60%): coins {(int)(Mathf.Clamp01(c)*100f)}% • gems {(int)(Mathf.Clamp01(g)*100f)}% • foes {(int)(Mathf.Clamp01(k)*100f)}%";
   }
   public void EquipWeapon(WeaponId id){
    if((int)id<0||(int)id>WeaponCatalog.MaxId)return;
    if(Save.weapons==null)Save.weapons=new List<int>();
    if((int)id>=0&&!Save.weapons.Contains((int)id))Save.weapons.Add((int)id);
    Save.equippedWeapon=(int)id;Persist();
    if(Player){EquippedWeapon.Equip(Player,id);}
    var weapon=CurrentWeapon;Sound("weapon_pickup");Tell("EQUIPPED  "+weapon.Name+"  /  "+weapon.Summary,4.5f);
   }
   public void UnequipWeapon(){
    Save.equippedWeapon=-1;Persist();
    if(Player)foreach(var old in Player.GetComponentsInChildren<EquippedWeapon>(true)){old.gameObject.SetActive(false);old.transform.SetParent(null);Destroy(old.gameObject);}
    Sound("power_select");Tell("BARE FISTS  —  visit the Arsenal to rearm.",3.5f);
   }
   public SkinDefinition CurrentSkin=>SkinCatalog.Get(Save.equippedSkin);
   public bool BuySkin(SkinId id){
    int skinIndex=(int)id;
    if(skinIndex<0||skinIndex>=SkinCatalog.Count||SkinCatalog.IsLegendary(id))return false;
    var def=SkinCatalog.Get(id);
    if(Save.skins==null)Save.skins=new List<int>{0};
    if(Save.skins.Contains(skinIndex))return false;
    if(Save.coins<def.CostCoins||Save.gems<def.CostGems){
     Sound("power_fail");
     Tell("Need "+(Save.coins<def.CostCoins?def.CostCoins+" Gold":def.CostGems+" Gems")+" for "+def.Name);
     return false;
    }
    Save.coins-=def.CostCoins;
    Save.gems-=def.CostGems;
    Save.skins.Add(skinIndex);
    Save.equippedSkin=skinIndex;
    Persist();
    if(Player)Player.ApplySkin(def);
    Sound("upgrade");
    Tell("UNLOCKED & EQUIPPED "+def.Name+"!",4.5f);
    return true;
   }
   public bool CraftSovereign(){
    int skinIndex=(int)SkinId.AetherSovereign;
    if(Save.skins==null)Save.skins=new List<int>{0};
    if(Save.skins.Contains(skinIndex))return false;
    if(Save.sovereignEssence<ChestSystem.SovereignCraftCost){
     Sound("power_fail");
     Tell($"Need {ChestSystem.SovereignCraftCost} Sovereign Essence ({Save.sovereignEssence}/{ChestSystem.SovereignCraftCost}).");
     return false;
    }
    Save.sovereignEssence-=ChestSystem.SovereignCraftCost;
    Save.skins.Add(skinIndex);
    Save.equippedSkin=skinIndex;
    Persist();
    var def=SkinCatalog.Get(SkinId.AetherSovereign);
    if(Player)Player.ApplySkin(def);
    Sound("level_clear");
    Tell("FORGED LEGENDARY OUTFIT: AETHER SOVEREIGN!",5f);
    return true;
   }
   public void SetVisualSkin(int skinId){
    if(skinId>=0&&(Save.skins==null||!Save.skins.Contains(skinId)||skinId>=SkinCatalog.Count))return;
    Save.visualSkin=skinId;
    Persist();
    if(Player)Player.ApplySkin(SkinCatalog.Get(Save.equippedSkin));
    Sound("power_select");
    Tell(skinId<0?"TRANSMOG CLEARED — showing equipped outfit.":("LOOK SET: "+SkinCatalog.Get(skinId).Name+" (keeping "+CurrentSkin.Name+" stats)"),4f);
   }
   public void EquipSkin(SkinId id){
    int skinIndex=(int)id;
    if(Save.skins==null||!Save.skins.Contains(skinIndex))return;
    Save.equippedSkin=skinIndex;
    Persist();
    var def=SkinCatalog.Get(id);
    if(Player)Player.ApplySkin(def);
    Sound("power_select");
    Tell("EQUIPPED OUTFIT: "+def.Name,4f);
   }
  public void ActivateCheckpoint(Vector3 position){Checkpoint=position;CheckpointActive=true;Sound("checkpoint");Tell("Checkpoint restored. Your trail is safe.");}
  public void Respawn(){verdantLanded=CheckpointActive;Player.Warp(Checkpoint);RealmVeil.Reveal(.1f,.45f);Player.Health=Player.MaxHealth;Player.Energy=100;CrumblePlatform.ResetAll();Sound("respawn");Vfx.Play("ga_vfx_Portal_01",Checkpoint,Quaternion.identity,1.1f);Tell("Returned to the checkpoint.");}
  public void Defeat(){if(Screen==GameScreen.Defeated)return;Pacing.Death();Screen=GameScreen.Defeated;Sound("defeat");if(CameraRig)CameraRig.ZoomBias=1.6f;}
   public void Finish(){if(Screen!=GameScreen.Playing)return;if(World.IsBoss&&Enemies.Exists(x=>x&&x.Boss&&x.Health>0)){Tell("Defeat the guardian to open this gate.");return;}
    // Anti-skip: the gate only opens at 60%+ completion (coins/gems/foes).
    if(Crypt&&Crypt.Active){Tell("Leave the crypt through its return shrine before finishing the chapter.");return;}
    if(!GateOpen()){Tell(GateSealedText(),4f);Sound("power_fail");return;}
    EarnedStars=GateStars(); Save.stars[Level-1]=Mathf.Max(Save.stars[Level-1],EarnedStars); if(Save.best[Level-1]<=0||Elapsed<Save.best[Level-1])Save.best[Level-1]=Elapsed;
    Save.NormalizeEndgame();
    if(DamageTaken==0)Save.noHitChapters[Level-1]=true;
    if((CoinsTotal<=0||Coins>=CoinsTotal)&&(GemsTotal<=0||Gems>=GemsTotal))Save.fullCollectChapters[Level-1]=true;
    var diff=EndgameSystem.EffectiveDifficulty(Save);
    if(diff==DifficultyTier.Sovereign)Save.realmShards+=3;
    else if(diff==DifficultyTier.Ascended){Save.realmShards+=6;Save.sovereignEssence+=5;}
    var medal=EndgameSystem.MedalFor(Level,Elapsed);
    if(Level==1){BuildProgression.Unlock(this,0);if(Save.weapons!=null&&!Save.weapons.Contains(0))Save.weapons.Add(0);}
    BuildProgression.OnChapterCleared(this,Level);
    if(Trial)Trial.BankChapterReward();
    Save.coins+=Coins+EarnedStars*10;Save.gems+=Gems;Save.unlocked=Mathf.Max(Save.unlocked,Mathf.Min(Campaign.Chapters,Level+1));Persist();Pacing.Close("completed");Screen=GameScreen.Complete;BeginStarReveal();ResponsiveUi.TriggerStarCascade(EarnedStars);ResponsiveUi.ShowBanner($"{Titles[Level-1]} CLEARED!  [{EndgameSystem.MedalName(medal)}]",Accent,3.2f);Sound("complete");
    RealmEventBus.Publish(new ChapterCompletedEvent(Level,EarnedStars,(int)diff,Elapsed,DamageTaken==0,(CoinsTotal<=0||Coins>=CoinsTotal)&&(GemsTotal<=0||Gems>=GemsTotal)));
    PlatformServices.Achievements.UnlockAchievement($"chapter_{Level}_clear");
  }
  public static string Clock(float seconds)=>$"{(int)seconds/60:00}:{(int)seconds%60:00}";
  float healthLag = 1f;
  void BoxOutline(Rect r,Color bg,Color border,float bw=2f){
   // Astral Sanctum: a recessed lapis slot with a fine rounded champagne hairline, no corner studs.
   if(Screen!=GameScreen.Playing&&AstralUI.Ready){if(Event.current.type==EventType.Repaint){var lapis=new Color(.031f,.051f,.092f,Mathf.Max(.55f,bg.a));GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0f,lapis,Vector4.zero,new Vector4(8,8,8,8));GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0f,new Color(AstralUI.GoldWarm.r,AstralUI.GoldWarm.g,AstralUI.GoldWarm.b,.45f),new Vector4(1.2f,1.2f,1.2f,1.2f),new Vector4(8,8,8,8));}return;}
   if(Screen!=GameScreen.Playing){ border=new Color(MenuGold.r,MenuGold.g,MenuGold.b,Mathf.Max(.55f,border.a)); bg=new Color(.015f,.035f,.075f,bg.a); }
   Box(r,bg);
   Box(new Rect(r.x,r.y,r.width,bw),border);
   Box(new Rect(r.x,r.yMax-bw,r.width,bw),border);
   Box(new Rect(r.x,r.y,bw,r.height),border);
   Box(new Rect(r.xMax-bw,r.y,bw,r.height),border);
   // Corner accents
   float cw=5f;
   Box(new Rect(r.x-1,r.y-1,cw,cw),border*1.3f);
   Box(new Rect(r.xMax-cw+1,r.y-1,cw,cw),border*1.3f);
   Box(new Rect(r.x-1,r.yMax-cw+1,cw,cw),border*1.3f);
   Box(new Rect(r.xMax-cw+1,r.yMax-cw+1,cw,cw),border*1.3f);
  }
  Texture2D LoadUITex(string subfolder, string name){
   string path = string.IsNullOrEmpty(subfolder) ? "UI/" + name : "UI/" + subfolder + "/" + name;
   var tex = Resources.Load<Texture2D>(path);
   if (!tex){
    var sp = Resources.Load<Sprite>(path);
    if (sp) tex = sp.texture;
   }
#if UNITY_EDITOR
   if (!tex){
    string diskPath = System.IO.Path.Combine(Application.dataPath, "Resources/" + path + ".png");
    if (System.IO.File.Exists(diskPath)){
     byte[] bytes = System.IO.File.ReadAllBytes(diskPath);
     tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
     tex.LoadImage(bytes);
    }
   }
#endif
   return tex;
  }
  Texture2D LoadButtonTex(string name) => LoadUITex("Buttons", name);
  bool uiTexturesLoaded;
  void LoadUITextures(){
   if(uiTexturesLoaded&&pixel)return;
   uiTexturesLoaded=true;
   if(!hudPanel)hudPanel=LoadUITex("Frames","UI_HUD_Panel");
   if(!iconWardrobe)iconWardrobe=LoadUITex("Icons","UI_Icon_Wardrobe");
   if(!iconAchievements)iconAchievements=LoadUITex("Icons","UI_Icon_Achievements");
   if(!iconBestiary)iconBestiary=LoadUITex("Icons","UI_Icon_Bestiary");
   if(!iconVault)iconVault=LoadUITex("Icons","UI_Icon_Vault");
   if(!chestNormal)chestNormal=LoadUITex("Icons","UI_Chest_Normal");
   if(!chestGolden)chestGolden=LoadUITex("Icons","UI_Chest_Golden");
   if(!chestEpic)chestEpic=LoadUITex("Icons","UI_Chest_Epic");
   if(!rewardHalo)rewardHalo=LoadUITex("Icons","UI_Reward_Halo");
   if(!btnBlade)btnBlade=LoadButtonTex("UI_Action_Blade_Attack_HoldToCharge");
   if(!btnJump)btnJump=LoadButtonTex("UI_Action_Jump_DoubleJump_x2");
   if(!btnDodge)btnDodge=LoadButtonTex("UI_Action_Dodge_Evade");
   if(!btnPower)btnPower=LoadButtonTex("UI_Action_ElementalPower");
   if(!btnParry)btnParry=LoadButtonTex("UI_Action_Parry_Defense");
   if(!btnSpell)btnSpell=LoadButtonTex("UI_Action_Spell_LockOn_HoldToLock");
   if(!btnPause)btnPause=LoadButtonTex("UI_Menu_Pause");
   if(!joyBase)joyBase=LoadButtonTex("UI_Move_Joystick_OuterBase");
   if(!joyKnob)joyKnob=LoadButtonTex("UI_Move_Joystick_InnerAnalog");
   if(!bgMainMenu)bgMainMenu=LoadUITex("Backgrounds","BG_MainMenu_Fullscreen_Landscape_Primary");
   if(!avatarAster)avatarAster=LoadUITex("Portraits","UI_Avatar_Aster_HP_Headshot");
   if(!btnPrimaryNorm)btnPrimaryNorm=LoadUITex("Buttons","UI_Button_Primary_Normal");
   if(!btnPrimaryHigh)btnPrimaryHigh=LoadUITex("Buttons","UI_Button_Primary_Highlighted");
   if(!btnStdNorm)btnStdNorm=LoadUITex("Buttons","UI_Button_Standard_Normal");
   if(!btnStdHigh)btnStdHigh=LoadUITex("Buttons","UI_Button_Standard_Highlighted");
   if(!btnSecNorm)btnSecNorm=LoadUITex("Buttons","UI_Button_Secondary_Small_Normal");
   if(!btnSecHigh)btnSecHigh=LoadUITex("Buttons","UI_Button_Secondary_Small_Highlighted");
   if(!panelLarge)panelLarge=LoadUITex("Frames","UI_Panel_Large_MenuFrame");
   if(!panelMedium)panelMedium=LoadUITex("Frames","UI_Panel_Medium_DialogFrame");
   if(!cardUnlocked)cardUnlocked=LoadUITex("Frames","UI_ChapterCard_Unlocked");
   if(!cardSelected)cardSelected=LoadUITex("Frames","UI_ChapterCard_Selected");
   if(!cardLocked)cardLocked=LoadUITex("Frames","UI_ChapterCard_Locked");
   if(!cardCompleted)cardCompleted=LoadUITex("Frames","UI_ChapterCard_Completed");
   if(!headerOrnament)headerOrnament=LoadUITex("Frames","UI_Header_Ornament");
   if(!dividerLine)dividerLine=LoadUITex("Frames","UI_Divider_Line");
   if(!barFrame)barFrame=LoadUITex("Frames","UI_ProgressBar_Frame");
   if(!barFill)barFill=LoadUITex("Frames","UI_ProgressBar_Fill");
   if(!resourceCapsule)resourceCapsule=LoadUITex("Frames","UI_Resource_Capsule");
   if(AstralUI.Ready){headerOrnament=AstralUI.Tex("sanctum_rule");dividerLine=AstralUI.Hairline;}
   if(!iconArsenal)iconArsenal=LoadUITex("Icons","UI_Icon_Arsenal");
   if(!iconAtlas)iconAtlas=LoadUITex("Icons","UI_Icon_Atlas");
   if(!iconBack)iconBack=LoadUITex("Icons","UI_Icon_Back");
   if(!iconClose)iconClose=LoadUITex("Icons","UI_Icon_Close");
   if(!iconCoin)iconCoin=LoadUITex("Icons","UI_Icon_Coin");
   if(!iconGem)iconGem=LoadUITex("Icons","UI_Icon_Gem");
   if(!iconLock)iconLock=LoadUITex("Icons","UI_Icon_Lock");
   if(!iconMainMenu)iconMainMenu=LoadUITex("Icons","UI_Icon_MainMenu");
   if(!iconNewJourney)iconNewJourney=LoadUITex("Icons","UI_Icon_NewJourney");
   if(!iconContinue)iconContinue=LoadUITex("Icons","UI_Icon_Play_Continue");
   if(!iconResume)iconResume=LoadUITex("Icons","UI_Icon_Play_Resume");
   if(!iconRestart)iconRestart=LoadUITex("Icons","UI_Icon_Restart");
   if(!iconSanctuary)iconSanctuary=LoadUITex("Icons","UI_Icon_Sanctuary");
   if(!iconStar)iconStar=LoadUITex("Icons","UI_Icon_Star");
  }
  void LoadButtonTextures() => LoadUITextures();
  void Styles(){
   LoadUITextures();
   if(title!=null)return;pixel=Texture2D.whiteTexture;
   title=new GUIStyle(GUI.skin.label){fontSize=44,fontStyle=FontStyle.Bold,wordWrap=true,alignment=TextAnchor.UpperLeft};
   title.normal.textColor=new Color(1f,.94f,.82f);
   titleC=new GUIStyle(title){alignment=TextAnchor.MiddleCenter,fontSize=50,wordWrap=false};
   label=new GUIStyle(GUI.skin.label){fontSize=22,wordWrap=true};label.normal.textColor=new Color(.88f,.95f,.96f);
   small=new GUIStyle(label){fontSize=16};
   button=new GUIStyle(GUI.skin.button){fontSize=20,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true};
   button.normal.textColor=new Color(1f,.96f,.88f);button.padding=new RectOffset(12,12,10,10);
   // Strip the skin's button chrome so the hand-drawn frames below show through.
   button.normal.background=button.hover.background=button.active.background=button.focused.background=null;
   center=new GUIStyle(GUI.skin.label){fontSize=17,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true};
   center.normal.textColor=new Color(.94f,.98f,1f);
   btnText=new GUIStyle(center){fontSize=19};
   btnText.normal.textColor=new Color(1f,.96f,.88f);
   big=new GUIStyle(center){fontSize=24};
   smallC=new GUIStyle(small){alignment=TextAnchor.MiddleCenter};
   tinyC=new GUIStyle(smallC){fontSize=13};tinyC.normal.textColor=new Color(.72f,.82f,.88f);
   fantasyHeading=Resources.Load<Font>("UI/Fonts/CinzelDecorative-Bold");
   fantasyButton=Resources.Load<Font>("UI/Fonts/Cinzel-Bold");
   fantasyBody=Resources.Load<Font>("UI/Fonts/CrimsonText-Regular");
   foreach(var heading in new[]{title,titleC}){if(fantasyHeading)heading.font=fantasyHeading;heading.fontStyle=FontStyle.Normal;heading.alignment=TextAnchor.MiddleCenter;}
   foreach(var action in new[]{button,center,btnText,big}){if(fantasyButton)action.font=fantasyButton;action.fontStyle=FontStyle.Normal;}
   foreach(var body in new[]{label,small,smallC,tinyC}){if(fantasyBody)body.font=fantasyBody;body.fontStyle=FontStyle.Normal;}
   titleC.fontSize=40;title.fontSize=36;small.fontSize=18;smallC.fontSize=18;tinyC.fontSize=16;
   circleFill=CircleTexture(false);circleRing=CircleTexture(true);
   if(AstralUI.Ready){title.normal.textColor=titleC.normal.textColor=AstralUI.GoldBright;}
  }
  // Anti-aliased filled circle / ring, tinted at draw time via GUI.color.
  Texture2D CircleTexture(bool ring){
   const int S=128;var t=new Texture2D(S,S,TextureFormat.ARGB32,false);
   var c=new Color[S*S];var mid=new Vector2((S-1)*.5f,(S-1)*.5f);
   for(int y=0;y<S;y++)for(int x=0;x<S;x++){
    float d=Vector2.Distance(new Vector2(x,y),mid);
    float a=ring?Mathf.Clamp01(5.5f-Mathf.Abs(d-(S*.5f-5f))):Mathf.Clamp01((S*.5f-1f)-d);
    c[y*S+x]=new Color(1f,1f,1f,a);
   }
   t.SetPixels(c);t.Apply();t.wrapMode=TextureWrapMode.Clamp;return t;
  }
  void Box(Rect r,Color color){GUI.color=color;GUI.DrawTexture(r,pixel);GUI.color=Color.white;}
  // Perf (Dec 2026): this ran for every label on every OnGUI event, allocating a
  // GUIStyle + GUIContent and re-measuring text in a shrinking loop (the bulk of the
  // 35-125 KB/frame garbage in the frame-cost census). Results are now memoized per
  // (style, text, rect, wrap) and fitted styles are shared per (style, size, wrap).
  static readonly bool menuVisualProbe=Array.IndexOf(Environment.GetCommandLineArgs(),"-menuVisualProbe")>=0;
  readonly Dictionary<(GUIStyle,string,int,int,bool,int),GUIStyle> fittedText=new Dictionary<(GUIStyle,string,int,int,bool,int),GUIStyle>();
  readonly Dictionary<(GUIStyle,int,bool),GUIStyle> fittedStyles=new Dictionary<(GUIStyle,int,bool),GUIStyle>();
  readonly GUIContent fitContent=new GUIContent();
  GUIStyle FittedStyle(GUIStyle source,int size,bool wrap){
   var key=(source,size,wrap);if(fittedStyles.TryGetValue(key,out var s))return s;
   s=new GUIStyle(source){wordWrap=wrap,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0),fontSize=size};fittedStyles[key]=s;return s;
  }
  GUIStyle FitText(GUIStyle source,Rect r,string value,bool wrap=false){
   if(GameLanguage.IsArabic)return source;
   float uiScale=ResponsiveUi.TextScale;
   int scalePct=Mathf.RoundToInt(uiScale*100f);
   var key=(source,value??"",Mathf.RoundToInt(r.width*4),Mathf.RoundToInt(r.height*4),wrap,scalePct);
   if(!menuVisualProbe&&fittedText.TryGetValue(key,out var known))return known;
   int maxCap=Mathf.Max(12,Mathf.FloorToInt(r.height*.88f));
   int size=Mathf.Min(maxCap,Mathf.Max(12,Mathf.RoundToInt(source.fontSize*uiScale)));
   fitContent.text=value;var fitted=FittedStyle(source,size,wrap);var content=fitContent;
   while(size>11&&(wrap?fitted.CalcHeight(content,r.width)>r.height:fitted.CalcSize(content).x>r.width)){size--;fitted=FittedStyle(source,size,wrap);}
   if(fittedText.Count>4096)fittedText.Clear();fittedText[key]=fitted;
   if(menuVisualProbe&&Event.current.type==EventType.Repaint&&(wrap?fitted.CalcHeight(content,r.width)>r.height+1:fitted.CalcSize(content).x>r.width+1))Debug.LogWarning("MENU_TEXT_OVERFLOW "+value);
   return fitted;
  }
  void Text(float x,float y,float w,float h,string value,GUIStyle st=null){
   var rect=new Rect(x,y,w,h);var source=st??label;
   GameLanguage.Label(rect,value,FitText(source,rect,value,source.wordWrap&&(value.Contains("\n")||h>=source.fontSize*1.6f)));
  }
  readonly Dictionary<(GUIStyle,int),GUIStyle> menuButtonStyles=new Dictionary<(GUIStyle,int),GUIStyle>();GUIStyle hudButtonStyle;readonly GUIStyle[] actionStyles=new GUIStyle[2],hintStyles=new GUIStyle[2];
  bool MenuButton(Rect r,string text,Texture2D icon=null,bool primary=false,bool smallBtn=false,GUIStyle st=null){
   bool hover=r.Contains(Event.current.mousePosition);
   var tex=hover?(primary?btnPrimaryHigh:smallBtn?btnSecHigh:btnStdHigh):(primary?btnPrimaryNorm:smallBtn?btnSecNorm:btnStdNorm);
   Color previous=GUI.color;
   GUI.color=GUI.enabled?Color.white:new Color(.6f,.6f,.6f,1);
   if(AstralUI.Ready){AstralUI.Slice(r,primary?"sanctum_cta":hover?"sanctum_tab_on":"sanctum_tab_off",GUI.color);icon=null;}
   else if(tex)GUI.DrawTexture(r,tex,ScaleMode.StretchToFill);
   else BoxOutline(r,new Color(.02f,.05f,.1f,.98f),MenuGold);
   float inset=r.width*(AstralUI.Ready?.06f:.115f);
   float iconSize=Mathf.Min(primary?30f:26f,r.height*.48f);
   if(icon){
    var iconRect=new Rect(GameLanguage.IsArabic?r.xMax-inset-iconSize:r.x+inset,r.center.y-iconSize*.5f,iconSize,iconSize);
    if(GameLanguage.IsArabic&&(icon==iconContinue||icon==iconBack||icon==iconResume))GUI.DrawTextureWithTexCoords(iconRect,icon,new Rect(1,0,-1,1));
    else GUI.DrawTexture(iconRect,icon,ScaleMode.ScaleToFit);
   }
   float textLeft=inset+(icon?iconSize+9f:0f);
   Rect textRect=new Rect(r.x+(GameLanguage.IsArabic?inset:textLeft),r.y+r.height*.22f,r.width-textLeft-inset,r.height*.56f);
   var styleKey=(st,primary?2:smallBtn?1:0);
   if(!menuButtonStyles.TryGetValue(styleKey,out var style)){
    style=new GUIStyle(st??(primary?big:smallBtn?smallC:btnText)){alignment=TextAnchor.MiddleCenter,wordWrap=false,font=st!=null&&st.font==GameLanguage.ArabicFont?st.font:fantasyButton?fantasyButton:btnText.font,fontStyle=FontStyle.Normal};
    style.fontSize=primary?23:smallBtn?16:19;
    if(st==tinyC)style.fontSize=14;
    style.normal.textColor=new Color(1f,.94f,.79f);
    menuButtonStyles[styleKey]=style;
   }
   style.normal.textColor=AstralUI.Ready?(hover&&!primary?AstralUI.GoldBright:AstralUI.Ivory):new Color(1f,.94f,.79f);
   GameLanguage.Label(textRect,text,FitText(style,textRect,text));
   GUI.color=previous;
   return GUI.Button(r,GUIContent.none,GUIStyle.none);
  }
  static readonly float[] frameDx=new float[4],frameDy=new float[4],frameUx={0,.12f,1-.12f,1},frameUy={1,1-.24f,.24f,0};
  void ImageFrame(Rect r,Texture2D texture,float edge=14f){
   if(!texture)return;
   float sx=.12f,sy=.24f;
   float[] dx=frameDx,dy=frameDy,ux=frameUx,uy=frameUy;
   dx[0]=r.x;dx[1]=r.x+edge;dx[2]=r.xMax-edge;dx[3]=r.xMax;dy[0]=r.y;dy[1]=r.y+edge;dy[2]=r.yMax-edge;dy[3]=r.yMax;
   for(int y=0;y<3;y++)for(int x=0;x<3;x++)GUI.DrawTextureWithTexCoords(new Rect(dx[x],dy[y],dx[x+1]-dx[x],dy[y+1]-dy[y]),texture,new Rect(ux[x],uy[y+1],ux[x+1]-ux[x],uy[y]-uy[y+1]));
  }
  void MenuCard(Rect r,bool selected=false){
   if(AstralUI.Ready){AstralUI.Card(r,selected);return;}
   GUI.color=Color.white;ImageFrame(r,selected?cardSelected:cardUnlocked,12f);
  }
  bool Button(float x,float y,float w,float h,string s){
   return MenuButton(new Rect(x,y,w,h),s);
  }
  void Panel(float x,float y,float w,float h){
   Rect r=new Rect(x,y,w,h);
   if(Screen==GameScreen.Playing&&GlassHud.Ready){GlassHud.Panel(r,Mathf.Min(14f,h*.5f));return;}
   if(Screen==GameScreen.Playing&&hudPanel){GUI.color=Color.white;ImageFrame(r,hudPanel,8f);return;}
   if(Screen!=GameScreen.Playing&&AstralUI.Ready){AstralUI.Board(r);return;}
   if(Screen!=GameScreen.Playing&&w>400&&h>150&&panelLarge){GUI.color=Color.white;ImageFrame(r,w<700?panelMedium:panelLarge,20f);return;}
   BoxOutline(r,new Color(.028f,.06f,.09f,.86f),Screen==GameScreen.Playing?Accent:MenuGold,1.5f);
  }
  // Values stay live; the generated panel provides the frame, never baked text.
  void HudMeter(Rect r,float fraction,Color fill,float lag=0f){
   if(Screen==GameScreen.Playing&&GlassHud.Ready){GlassHud.Meter(r,fraction,fill,lag);return;}
   ImageFrame(r,hudPanel,4f);
   Rect inner=new Rect(r.x+4,r.y+4,r.width-8,r.height-8);
   if(lag>fraction)Box(new Rect(inner.x,inner.y,inner.width*Mathf.Clamp01(lag),inner.height),new Color(1f,.64f,.3f,.8f));
   Box(new Rect(inner.x,inner.y,inner.width*Mathf.Clamp01(fraction),inner.height),fill);
  }
  bool HudButton(Rect r,string caption){
   if(GlassHud.Ready)GlassHud.Panel(r,Mathf.Min(14f,r.height*.5f),r.Contains(Event.current.mousePosition));
   else{
   GUI.color=r.Contains(Event.current.mousePosition)?new Color(1f,1f,1f,.85f):Color.white;
   ImageFrame(r,hudPanel,8f);GUI.color=Color.white;}
   var style=hudButtonStyle??=new GUIStyle(center){font=fantasyButton,fontSize=16,wordWrap=false};
   Rect content=new Rect(r.x+12,r.y+10,r.width-24,r.height-20);
   GameLanguage.Label(content,caption,FitText(style,content,caption));
   return GUI.Button(r,GUIContent.none,GUIStyle.none);
  }
  public void SelectWardrobePreview(int id){
   wardrobePreviewSkin=Mathf.Clamp(id,0,SkinCatalog.Count-1);
   skinPage=wardrobePreviewSkin/5;
   if(!wardrobePreview)wardrobePreview=gameObject.AddComponent<WardrobePreview>();
   wardrobePreview.Show(SkinCatalog.Get(wardrobePreviewSkin));
  }
  public bool ShouldDrawMenuBackdrop(){
   bool loadingActive=(requestedChapter>0||IsLoadingChapter)&&AstralUI.Ready;
   bool overlayModal=loadingActive||showTouchCustomizer||showDeveloperPrompt||confirmNewJourney||showEndgame||((showBuild||showSkins||showArsenal||showCodex||showVault||showAchievements)&&(Screen==GameScreen.Settings||Screen==GameScreen.Paused));
   bool live3D=(Screen==GameScreen.Playing||showEnding)&&!overlayModal;
   return !live3D;
  }
  void OnGUI(){
   LoadButtonTextures();
   // Only the in-game HUD needs a live Player; menus must draw and respond even
   // if startup level construction ever fails.
   if(Screen==GameScreen.Playing&&!Player)return;
   Styles();
   if(ShouldDrawMenuBackdrop()&&UnityEngine.Screen.width>0&&UnityEngine.Screen.height>0){
    GUI.matrix=Matrix4x4.identity;
    Box(new Rect(0,0,UnityEngine.Screen.width,UnityEngine.Screen.height),new Color(.012f,.02f,.038f,1f));
   }
   ResponsiveUi.ApplyGuiMatrix();
   if(showTouchCustomizer){DrawTouchCustomizer();return;}
   if((requestedChapter>0||IsLoadingChapter)&&AstralUI.Ready){AstralLoading(IsLoadingChapter?loadingTargetChapter:requestedChapter);return;}
   if(showDeveloperPrompt){DeveloperModeView();return;}
   if(confirmNewJourney){NewJourneyConfirmView();return;}
   if(DeveloperMode)Text(440,4,400,22,"DEVELOPER MODE / TEST SESSION",tinyC);
   if(showEnding){EndingView();return;}
   if(showEndgame){EndgameHubView();return;}
   if(showBuild&&(Screen==GameScreen.Settings||Screen==GameScreen.Paused)){BuildView();return;}
   if(showSkins&&!showVault&&(Screen==GameScreen.Settings||Screen==GameScreen.Paused)){WardrobeView();return;}
   if(showArsenal&&(Screen==GameScreen.Settings||Screen==GameScreen.Paused)){ArsenalView();return;}
   if(showCodex&&(Screen==GameScreen.Settings||Screen==GameScreen.Paused)){BestiaryView();if(RewardedAdManager.IsShowing)RewardedAdManager.DrawGUI(pixel,titleC,smallC,btnText);return;}
   if(showVault&&(Screen==GameScreen.Settings||Screen==GameScreen.Paused)){VaultView();if(RewardedAdManager.IsShowing)RewardedAdManager.DrawGUI(pixel,titleC,smallC,btnText);return;}
   if(showAchievements&&(Screen==GameScreen.Settings||Screen==GameScreen.Paused)){AchievementsView();return;}
   if(Screen==GameScreen.Playing){
    // Health & Realm Banner
    Panel(24,20,380,146);
    if(avatarAster){
     if(GlassHud.Ready){GUI.DrawTexture(new Rect(33,29,72,72),avatarAster,ScaleMode.ScaleAndCrop,true,0f,Color.white,Vector4.zero,new Vector4(9,9,9,9));GlassHud.Frame(new Rect(32,28,74,74));}
     else{
     Box(new Rect(32,28,74,74),new Color(.02f,.06f,.09f,.92f));
     GUI.DrawTexture(new Rect(33,29,72,72),avatarAster,ScaleMode.ScaleToFit);
     BoxOutline(new Rect(32,28,74,74),Color.clear,MenuGold,1f);}
    }
    float textX=avatarAster?114:42;
    Text(textX,30,276,20,InSanctumHub?"ASTRAL SANCTUM":$"REALM {Realm+1}  /  {Realms[Realm]}",small);
    Text(textX,51,276,25,InSanctumHub?"Sanctuary Hub":Titles[Level-1]);

    float targetH=Player?Mathf.Clamp01((float)Player.Health/Player.MaxHealth):1f;
    healthLag=Mathf.Lerp(healthLag,targetH,Time.unscaledDeltaTime*3.5f);
    HudMeter(new Rect(textX,82,200,16),targetH,new Color(.85f,.18f,.22f),healthLag);
    Text(textX+208,80,68,20,$"HP {(Player?Player.Health:8)}/{(Player?Player.MaxHealth:8)}",tinyC);
    Text(textX,106,280,20,$"WEAPON  {CurrentWeapon.Name}",small);
    if(Player&&Player.CounterReady)Text(textX,124,280,18,"COUNTER READY  /  STRIKE NOW",tinyC);
    if(Combo>=3){Panel(textX,172,140,28);Text(textX+10,177,122,18,$"COMBO  x{Combo}",small);}
    if(CombatStyle.RankIndex>0){
     Color rc=CombatStyle.RankColor;
     Panel(1078,196,174,88);
     GUI.color=rc;Text(1090,202,68,46,CombatStyle.RankLabel,big);GUI.color=Color.white;
     Text(1152,208,92,20,CombatStyle.RankSubtitle,tinyC);
     HudMeter(new Rect(1090,248,150,7),CombatStyle.DecayFraction,rc);
     Text(1090,260,150,18,$"+{Mathf.RoundToInt((CombatStyle.BurstGainMultiplier-1f)*100f)}% BURST  +{Mathf.RoundToInt((CombatStyle.GoldBonusMultiplier-1f)*100f)}% GOLD",tinyC);
    }

    // Collectibles + gate progress panel (also hosts active Sanctum Hub / Rift / Pantheon summary)
    Panel(418,20,230,94);
    if(Rift&&Rift.Active){
     string rTag=Rift.Mode==RiftMode.Daily?"DAILY RIFT":Rift.Mode==RiftMode.Weekly?"WEEKLY RIFT":"FRACTURED RIFT";
     Text(432,28,205,18,$"{rTag} • F{Rift.Floor}",small);
     Text(432,50,205,22,$"{Rift.BankedShards} Shards  •  {Rift.BankedEssence} Ess",small);
     Text(432,74,205,20,$"{Rift.BankedGold}G  •  {Rift.BankedGems} Gems  •  Seed {Rift.Seed%10000:0000}",tinyC);
    }else if(Pantheon&&Pantheon.Active){
     float vm=EndgameSystem.VowRewardMultiplier(PantheonBossRush.CurrentVows);
     Text(432,28,205,18,Pantheon.IsRematch?"GUARDIAN REMATCH":$"PANTHEON {Pantheon.CurrentBossIndex+1}/6",small);
     Text(432,50,205,22,$"Score {Pantheon.Score}  •  Vow ×{vm:0.00}",small);
     Text(432,74,205,20,$"Elapsed {Clock(Pantheon.RunElapsed)}",tinyC);
    }else{
     Text(432,28,205,18,InSanctumHub?"SANCTUM HUB":"TRAIL FINDINGS",small);
     if(iconCoin&&iconGem){
      GUI.DrawTexture(new Rect(432,48,22,22),iconCoin,ScaleMode.ScaleToFit);
      PopText(458,47,55,26,$"{(InSanctumHub?Save.coins:Coins):00}",label,CounterPop(Coins,ref seenCoins,ref coinPopAt));
      GUI.DrawTexture(new Rect(520,48,20,22),iconGem,ScaleMode.ScaleToFit);
      PopText(544,47,55,26,$"{(InSanctumHub?Save.gems:Gems)}",label,CounterPop(Gems,ref seenGems,ref gemPopAt));
     }else{
      Text(432,48,205,30,$"◉ {(InSanctumHub?Save.coins:Coins):00}    ◆ {(InSanctumHub?Save.gems:Gems)}");
     }
     Text(432,74,205,20,InSanctumHub?"TRAINING COURTYARD":Crypt&&Crypt.Active?Crypt.Status:Astral?Astral.Counter:Storm?Storm.Counter:Adventure?Adventure.Counter:GateOpen()?"GATE OPEN  "+new string('★',GateStars()):"GATE "+(int)(Completion()*100f)+"%  -  need 60%",small);
    }

    // Power Selector, Element Quick-Wheel & Energy Bar
    Color activeElemCol=AccessibilityUi.ElementColor(Player.Power);
    if(HudButton(new Rect(660,20,205,48),AccessibilityUi.ElementLabel(Player.Power)+" ▾")){elementWheelOpen=!elementWheelOpen;Sound("power_select");}
    if(elementWheelOpen){
     for(int ew=0;ew<3;ew++){
      Rect wr=new Rect(660+ew*69,70,67,30);
      GUI.color=Player.Power==ew?AccessibilityUi.ElementColor(ew):Color.white;
      if(HudButton(wr,AccessibilityUi.ElementSymbol(ew)+(ew==0?" EM":ew==1?" FR":" GA"))){Player.Power=ew;elementWheelOpen=false;Sound("power_select");}
      GUI.color=Color.white;
     }
    }else{
     Text(660,70,205,16,"AETHER",tinyC);
    }
    float enFrac=Mathf.Clamp01(Player.Energy/100f);
    HudMeter(new Rect(660,elementWheelOpen?104:88,205,14),enFrac,activeElemCol);
    // REALM BURST gauge (Round 12): fills from hits, kills and perfect defence; POWER at 100% unleashes it.
    if(Player.CombatV2Active&&!elementWheelOpen){
     bool full=Player.BurstReady;float pulse=.7f+.3f*Mathf.Sin(Time.unscaledTime*6.5f);
     HudMeter(new Rect(660,106,205,7),Player.BurstGauge/100f,full?new Color(1f,.82f,.35f,pulse):new Color(1f,.72f,.3f,.85f));
     if(full)Text(660,113,205,16,"REALM BURST "+InputBindings.Prompt(GameAction.Power,Save),tinyC);
    }

    // Live timer + Speedrun PB split + clickable pause + unified 25-chapter map.
    Panel(882,20,135,48);Text(894,25,111,22,$"TIME {Clock(Elapsed)}",smallC);
    float pb=Save!=null&&Level-1<Save.best.Length?Save.best[Level-1]:0f;
    if(pb>0.1f){
     float diff=Elapsed-pb;
     Text(886,47,127,18,$"PB {Clock(pb)} {(diff<=0f?"-":"+")}{Mathf.Abs(diff):0.0}s",tinyC);
    }else{
     Text(886,47,127,18,"FIRST RUN",tinyC);
    }
    if(GlassHud.Ready?GlassHud.IconButton(new Rect(1035,20,120,48),"g_pause"):HudButton(new Rect(1035,20,120,48),"PAUSE"))Pause();
    var verdantStep=GetVerdantGuidance(out var verdantDestination);
    if(World)UnifiedMapHud(verdantStep,verdantDestination);
    bool verdant=verdantStep!=VerdantStep.Inactive;
    bool showVerdantIntro=TryGetVerdantIntroBounds(verdantStep,out var verdantIntroCard);
    // Active Trial / Objective Tracker card
    if(verdant){
     DrawVerdantGuidance(verdantStep,verdantDestination);
     DrawVerdantCacheHint(verdantStep);
    }
    if(Trial&&(Trial.Active||Trial.Completed)){
     float trialY=verdant?298:174;
     Panel(24,trialY,270,44);
     Text(34,trialY+6,250,18,Trial.Title,small);
     Text(34,trialY+24,250,16,Trial.Status,tinyC);
    }else if(!verdant&&!heartwoodGuardian&&!EncounterPilotHasCue&&Adventure&&!Adventure.Ready){
     Panel(24,174,270,38);
     Text(34,182,250,22,Adventure.Counter,small);
    }

     foreach(var foe in Enemies){if(!foe||!foe.gameObject.activeInHierarchy||foe.Boss||foe.Health<=0||IsMarkedPilotOracle(foe)||Vector3.Distance(Player.transform.position,foe.transform.position)>12)continue;Vector3 v=Camera.main.WorldToViewportPoint(foe.transform.position+Vector3.up*(foe.Kind==6?2.9f:2.1f));float x=v.x*1280,y=(1-v.y)*720;if(v.z<=0||y<175||y>540||x<45||x>1235)continue;Color weakCol=AccessibilityUi.ElementColor(foe.WeakElement);Box(new Rect(x-34,y,68,7),new Color(.03f,.07f,.08f,.85f));Box(new Rect(x-40,y,5,7),weakCol);Box(new Rect(x-33,y+1,66*Mathf.Clamp01(foe.Health/foe.MaxHealth),5),weakCol);Text(x-54,y-4,16,16,AccessibilityUi.ElementSymbol(foe.WeakElement),tinyC);
      if(Enemy.PoiseSystem&&foe.MaxPoise>0f){bool broken=foe.Broken;Box(new Rect(x-34,y+8,68,4),new Color(.03f,.07f,.08f,.8f));Box(new Rect(x-33,y+9,66*(broken?1f:Mathf.Clamp01(foe.Poise/foe.MaxPoise)),2),broken?new Color(1f,.8f,.3f,.6f+.4f*Mathf.Sin(Time.unscaledTime*10f)):new Color(.95f,.93f,.85f,.8f));if(broken)Text(x-52,y-22,104,18,"EXECUTE! "+InputBindings.Prompt(GameAction.Attack,Save),tinyC);}}
    // Boss Bar
    var boss=Enemies.Find(x=>x&&x.Boss&&x.Health>0);
    if(Crypt&&Crypt.Active&&Crypt.Room==4)boss=Crypt.Foes.Find(x=>x&&x.gameObject.activeInHierarchy&&x.Health>0);
    if(boss&&!HeartwoodIsWaiting(boss)&&Vector3.Distance(Player.transform.position,boss.transform.position)<32){
     Panel(418,122,472,60);
     Text(438,128,432,26,boss.Kind==31?"FRACTURE KEEPER / PHASE "+boss.BossPhase+" / "+(boss.AstralWard?WardNames[boss.BossPhase-1]+" WARD":"EXPOSED"):boss.DisplayName+(boss.Boss?"   PHASE "+boss.BossPhase+"/3":"   OATHKEEPER'S VIGIL"),small);
     HudMeter(new Rect(438,160,432,14),Mathf.Clamp01(boss.Health/boss.MaxHealth),new Color(.85f,.18f,.22f));
     if(Enemy.PoiseSystem&&boss.MaxPoise>0f){bool broken=boss.Broken;Box(new Rect(438,176,432,4),new Color(.03f,.07f,.08f,.8f));Box(new Rect(438,176,432*(broken?1f:Mathf.Clamp01(boss.Poise/boss.MaxPoise)),4),broken?new Color(1f,.8f,.3f,.6f+.4f*Mathf.Sin(Time.unscaledTime*10f)):new Color(.95f,.93f,.85f,.85f));if(broken)Text(438,182,432,18,"STAGGERED — EXECUTE! "+InputBindings.Prompt(GameAction.Attack,Save),tinyC);}
    }

    // Boss title card: fades in, holds, fades out on guardian levels.
    if(Time.unscaledTime<bossIntroUntil){
     float remain=bossIntroUntil-Time.unscaledTime,total=4.4f,age=total-remain;
     float alpha=age<.5f?age/.5f:remain<1f?remain/1f:1f;
     var intro=Enemies.Find(x=>x&&x.Boss);
     string introName=intro?intro.DisplayName:"GUARDIAN";
     GUI.color=new Color(1f,1f,1f,alpha*.82f);
     Box(new Rect(0,168,1280,4),Accent);
     Box(new Rect(0,288,1280,4),Accent);
     Box(new Rect(0,172,1280,116),new Color(.01f,.03f,.05f,alpha*.66f));
     GUI.color=new Color(1f,1f,1f,alpha);
     Text(140,188,1000,40,"✦  GUARDIAN OF THE "+Realms[Realm]+"  ✦",tinyC);
     GameLanguage.Label(new Rect(90,216,1100,58),introName,titleC);
     Text(140,276,1000,20,"Break the corruption. Dodge the red warnings.",tinyC);
     GUI.color=Color.white;
    }

    DrawHeartwoodCue();
    DrawEncounterPilot();
    if(Time.unscaledTime<noticeUntil&&!HeartwoodRevealActive){
     if(verdant||heartwoodGuardian||Level==12||Level==13||Level==18||Level==23){
      if(TryGetVerdantNoticeBounds(verdantIntroCard,out var noticeCard)){
       Panel(noticeCard.x,noticeCard.y,noticeCard.width,noticeCard.height);
       Text(noticeCard.x+15,noticeCard.y+6,334,45,Notice,small);
      }
     }else{
      Panel(260,192,760,62);
      Text(282,204,716,48,Notice,small);
     }
    }

    // Off-screen danger arrows: pulsing diamonds on the screen edge point at
    // telegraphing enemies outside the view, so nothing hits from off-screen
    // without warning.
    if(Camera.main){
     foreach(var foe in Enemies){
      if(!foe||foe.Health<=0||!foe.Telegraphing)continue;
      if(Vector3.Distance(Player.transform.position,foe.transform.position)>34)continue;
      Vector3 v=Camera.main.WorldToViewportPoint(foe.transform.position+Vector3.up*1.2f);
      bool behind=v.z<0f;
      float vx=behind?-v.x:v.x;
      if(!behind&&v.x>.04f&&v.x<.96f&&v.y>.06f&&v.y<.94f)continue;
      float sx=Mathf.Clamp(vx,.05f,.95f)*1280f;
      float sy=(1f-Mathf.Clamp(v.y,.07f,.93f))*720f;
      float ang=Mathf.Atan2(sy-360f,sx-640f)*Mathf.Rad2Deg+45f;
      float pulse=.5f+.45f*Mathf.Sin(Time.unscaledTime*9f);
      Color warn=new Color(1f,.28f,.2f,pulse);
      var matrix=GUI.matrix;
      GUIUtility.RotateAroundPivot(ang,new Vector2(sx,sy));
      Box(new Rect(sx-11,sy-11,22,22),warn);
      GUI.matrix=matrix;
     }
     if(World&&World.IsBoss&&CombatTelegraph.Active!=null){
      foreach(var tele in CombatTelegraph.Active){
       if(!tele)continue;
       if(Vector3.Distance(Player.transform.position,tele.transform.position)>34f)continue;
       Vector3 tv=Camera.main.WorldToViewportPoint(tele.transform.position+Vector3.up*.4f);
       bool tbehind=tv.z<0f;
       float tvx=tbehind?-tv.x:tv.x;
       if(!tbehind&&tv.x>.04f&&tv.x<.96f&&tv.y>.06f&&tv.y<.94f)continue;
       float tsx=Mathf.Clamp(tvx,.05f,.95f)*1280f;
       float tsy=(1f-Mathf.Clamp(tv.y,.07f,.93f))*720f;
       float tang=Mathf.Atan2(tsy-360f,tsx-640f)*Mathf.Rad2Deg+45f;
       float tpulse=.5f+.45f*Mathf.Sin(Time.unscaledTime*11f);
       Color twarn=new Color(1f,.55f,.15f,tpulse);
       var tmatrix=GUI.matrix;
       GUIUtility.RotateAroundPivot(tang,new Vector2(tsx,tsy));
       Box(new Rect(tsx-9,tsy-9,18,18),twarn);
       GUI.matrix=tmatrix;
      }
     }
    }
    // Trial box removed per user request for uncluttered playfield.

    AccessibilityUi.DrawIndicators(this,tinyC);
    if(Player.HasGrappleTarget&&Camera.main&&(verdantStep!=VerdantStep.Crossing||Player.GrappleIsCombat)){
     Vector3 gv=Camera.main.WorldToViewportPoint(Player.GrappleIndicatorPos);
     if(gv.z>0f&&gv.x>.04f&&gv.x<.96f&&gv.y>.06f&&gv.y<.94f){
      float gx=gv.x*1280f,gy=(1f-gv.y)*720f;
      Color gc=Player.GrappleIsCombat?new Color(1f,.5f,.25f,.9f):new Color(.4f,.95f,1f,.9f);
      var gm=GUI.matrix;GUIUtility.RotateAroundPivot(45f,new Vector2(gx,gy));
      Box(new Rect(gx-9,gy-9,18,18),gc);
      GUI.matrix=gm;
      if(!Application.isMobilePlatform)Text(gx-22,gy+10,44,18,InputBindings.Prompt(GameAction.Grapple,Save),tinyC);
     }
    }
    bool showTouchUI=Application.isMobilePlatform||Application.isEditor;
    if(showTouchUI){
     Vector2 stickPos=TouchRouter.StickCenter();
     if(GlassHud.Ready){
      // Glass HUD: see-through discs, white SDF icons, custom opacity & left-handed support.
      GlassHud.Stick(stickPos,86,touch.Move,50);
      int el=Mathf.Clamp(Player.Power,0,2);Color elem=AccessibilityUi.ElementColor(el);
      GlassHud.Button(TouchRouter.ActionRect(2),"g_sword",touch.BladeHeld||AttackHeld,null,.5f,true);
      GlassHud.Button(TouchRouter.ActionRect(3),"g_jump",touch.Jump||JumpHeld);
      GlassHud.Button(TouchRouter.ActionRect(0),"g_dash",touch.Dodge||DashPressed,null,.52f);
      GlassHud.Button(TouchRouter.ActionRect(1),el==0?"g_flame":el==1?"g_frost":"g_gale",touch.Power||CastPressed,Player.BurstReady?new Color(1f,.85f,.4f):Player.Energy>=28-Save.powerRank*2?elem:GlassHud.IconDim,.5f,Player.BurstReady);
      if(Player.CombatV2Active)GlassHud.GaugeRing(TouchRouter.ActionRect(1),Player.BurstGauge/100f,elem,Player.BurstReady);
      GlassHud.Button(TouchRouter.ActionRect(4),"g_shield",touch.Parry||ParryPressed,null,.48f);
      GlassHud.Button(TouchRouter.ActionRect(5),"g_spark",touch.SpellHeld||SpellHeld,Player.Energy>=15?elem:GlassHud.IconDim,.54f);
      if(Player.HasGrappleTarget)GlassHud.Button(TouchRouter.ActionRect(6),"g_grapple",touch.Grapple||GrapplePressed,Player.GrappleIsCombat?new Color(1f,.5f,.28f):new Color(.45f,.95f,1f),.52f,true);
      GlassHud.Button(TouchRouter.ActionRect(7),"g_lock",SoftLock.HardLocked,SoftLock.HardLocked?new Color(1f,.92f,.4f):null,.5f,SoftLock.HardLocked);
     }else{
     float jx=stickPos.x,jy=stickPos.y,jr=86;
     if(joyBase){
      GUI.color=new Color(1,1,1,.8f*GlassHud.CustomOpacity);
      GUI.DrawTexture(new Rect(jx-jr,jy-jr,jr*2,jr*2),joyBase);
      GUI.color=Color.white;
      float kw=58f;
      if(joyKnob)GUI.DrawTexture(new Rect(jx+touch.Move.x*50-kw*.5f,jy-touch.Move.y*50-kw*.5f,kw,kw),joyKnob);
     }else{
      GUI.color=new Color(.02f,.05f,.09f,.42f);GUI.DrawTexture(new Rect(jx-jr,jy-jr,jr*2,jr*2),circleFill);
      GUI.color=new Color(Accent.r,Accent.g,Accent.b,.5f);GUI.DrawTexture(new Rect(jx-jr,jy-jr,jr*2,jr*2),circleRing);
      GUI.color=new Color(.06f,.13f,.18f,.9f);GUI.DrawTexture(new Rect(jx-25,jy-25,50,50),circleFill);
      GUI.color=new Color(Accent.r,Accent.g,Accent.b,.95f);
      GUI.DrawTexture(new Rect(jx+touch.Move.x*50-19,jy-touch.Move.y*50-19,38,38),circleFill);
      GUI.color=Color.white;
      Text(jx-60,jy+jr+6,120,18,"MOVE",tinyC);
     }
     RoundButton(TouchRouter.ActionRect(2),btnBlade,"ATTACK","HOLD TO CHARGE",true,touch.BladeHeld||AttackHeld);
     RoundButton(TouchRouter.ActionRect(3),btnJump,"JUMP","×2",false,touch.Jump||JumpHeld);
     RoundButton(TouchRouter.ActionRect(0),btnDodge,"DODGE","",false,touch.Dodge||DashPressed);
     RoundButton(TouchRouter.ActionRect(1),btnPower,"POWER","",false,touch.Power||CastPressed);
     RoundButton(TouchRouter.ActionRect(4),btnParry,"PARRY","",false,touch.Parry||ParryPressed);
     RoundButton(TouchRouter.ActionRect(5),btnSpell,"SPELL","HOLD",false,touch.SpellHeld||SpellHeld);
     }
    }
    if(InSanctumHub)Hub.DrawHUD(this,smallC,tinyC,MenuGold,MenuBlue);
    if(Rift&&Rift.Active)Rift.DrawHUD(this,titleC,smallC,tinyC);
    if(Pantheon&&Pantheon.Active)Pantheon.DrawHUD(this,titleC,smallC,tinyC);
    if(showVerdantIntro)DrawVerdantIntro(verdantIntroCard);
    else if(!verdant&&!EncounterPilotHasCue)DialogueCard.DrawGUI(this,avatarAster,small,tinyC,MenuGold,MenuBlue);
    if(!Application.isMobilePlatform){
     string promptBar=$"Move   •   {InputBindings.Prompt(GameAction.Jump,Save)} Jump   •   {InputBindings.Prompt(GameAction.Dash,Save)} Dash   •   {InputBindings.Prompt(GameAction.Attack,Save)} Attack   •   {InputBindings.Prompt(GameAction.Power,Save)} Power   •   {InputBindings.Prompt(GameAction.Parry,Save)} Parry   •   {InputBindings.Prompt(GameAction.Spell,Save)} Spell   •   {InputBindings.Prompt(GameAction.Grapple,Save)} Grapple   •   {InputBindings.Prompt(GameAction.LockOn,Save)} Lock   •   {InputBindings.Prompt(GameAction.FieldMap,Save)} Map";
     Text(100,685,1080,24,promptBar,tinyC);
    }
    return;
   }

   // Backdrop Dimmer & Menu Background
   if(bgMainMenu){
    GUI.DrawTexture(new Rect(0,0,1280,720),bgMainMenu,ScaleMode.ScaleAndCrop);
    if(AstralUI.Ready){if(Screen==GameScreen.Menu){GUI.color=Color.white;GUI.DrawTexture(new Rect(0,0,1280,720),AstralUI.Fade,ScaleMode.StretchToFill,true);}else Box(new Rect(0,0,1280,720),AstralUI.Veil);}
    else Box(new Rect(0,0,1280,720),new Color(.015f,.03f,.045f,Screen==GameScreen.Menu?.32f:.78f));
   }else{
    Box(new Rect(0,0,1280,720),new Color(.015f,.03f,.045f,.75f));
   }

   if(Screen==GameScreen.Menu&&AstralUI.Ready){AstralMainMenu();return;}
   if(Screen==GameScreen.Menu){
    LanguageButton();
    Text(240,48,800,24,"A 3D ADVENTURE",tinyC);
    Text(140,74,1000,68,"LEGENDS OF THE LOST REALMS",titleC);
    if(headerOrnament)GUI.DrawTexture(new Rect(440,144,400,26),headerOrnament,ScaleMode.ScaleToFit);
    else{Box(new Rect(440,154,400,2),new Color(Accent.r,Accent.g,Accent.b,.55f));Box(new Rect(628,151,24,8),Accent);}
    Text(240,174,800,44,"Six realms. One lost heart.\nCross the floating isles, master elemental blades, restore the ancient portals.",smallC);

    if(resourceCapsule)GUI.DrawTexture(new Rect(310,224,660,38),resourceCapsule,ScaleMode.StretchToFill);
    // Resource artwork does not depend on the device font's symbol coverage.
    Text(328,232,180,22,$"{Save.unlocked}/{Campaign.Chapters} CHAPTERS",tinyC);
    journeyIcons[0]=iconStar;journeyIcons[1]=iconCoin;journeyIcons[2]=iconGem;
    journeyValues[0]=TotalStars()+"/"+Campaign.Stars;journeyValues[1]=Save.coins.ToString();journeyValues[2]=Save.gems.ToString();
    for(int i=0;i<3;i++){float x=530+i*140;if(journeyIcons[i])GUI.DrawTexture(new Rect(x,232,22,22),journeyIcons[i],ScaleMode.ScaleToFit);Text(x+26,232,100,22,journeyValues[i],tinyC);}

    if(MenuButton(new Rect(410,278,460,66),"CONTINUE JOURNEY",iconContinue,primary:true))RequestChapter(Save.unlocked);
    if(MenuButton(new Rect(440,356,400,56),"REALM ATLAS",iconAtlas))Screen=GameScreen.Map;
    if(MenuButton(new Rect(440,424,400,56),"SANCTUARY",iconSanctuary))Screen=GameScreen.Settings;
    if(MenuButton(new Rect(440,492,400,56),"NEW JOURNEY",iconNewJourney))RequestNewJourney();
    DeveloperModeButton(new Rect(440,558,400,48));
    if(!string.IsNullOrEmpty(ChapterLoadError))Text(280,612,720,48,ChapterLoadError,smallC);

    Text(240,672,800,22,DeveloperMode?"TEST SESSION   *   NORMAL JOURNEY SAVE UNCHANGED":"UNITY 3D EDITION   *   TOUCH + KEYBOARD   *   JOURNEY AUTOSAVES",tinyC);
    return;
   }

   if(Screen==GameScreen.Map){
    Panel(45,35,1190,650);

    Text(80,52,600,48,"Realm Atlas",title);
    if(headerOrnament)GUI.DrawTexture(new Rect(80,100,320,20),headerOrnament,ScaleMode.ScaleToFit);

    if(AstralUI.Ready)AstralUI.Recess(new Rect(720,52,480,42));else if(resourceCapsule)GUI.DrawTexture(new Rect(720,52,480,42),resourceCapsule,ScaleMode.StretchToFill);
    if(iconCoin&&iconGem&&iconStar){
     GUI.DrawTexture(new Rect(770,62,22,22),iconCoin,ScaleMode.ScaleToFit);
     Text(800,62,80,24,$"{Save.coins}",small);
     GUI.DrawTexture(new Rect(900,62,22,22),iconGem,ScaleMode.ScaleToFit);
     Text(930,62,80,24,$"{Save.gems}",small);
     GUI.DrawTexture(new Rect(1030,62,22,22),iconStar,ScaleMode.ScaleToFit);
     Text(1060,62,110,24,$"{TotalStars()}/{Campaign.Stars} Stars",small);
    }else{
     Text(740,62,440,24,$"Treasury: {Save.coins} Gold  •  {Save.gems} Gems  •  {TotalStars()}/{Campaign.Stars} Stars",small);
    }

    if(dividerLine)GUI.DrawTexture(new Rect(80,128,1120,16),dividerLine,ScaleMode.StretchToFill);
    else Box(new Rect(80,135,1120,2),new Color(Accent.r,Accent.g,Accent.b,.35f));

    bool prevEnabled=GUI.enabled;
    for(int slot=0;slot<15;slot++){
     int i=atlasPage*15+slot;if(i>=Campaign.Chapters)break;
     float x=80+(slot%5)*228,y=150+(slot/5)*150;
     bool unlocked=(Application.isEditor&&Array.IndexOf(Environment.GetCommandLineArgs(),"-menuVisualProbe")<0)||i+1<=Save.unlocked;
     bool completed=unlocked&&Save.stars[i]>=3;
     bool selected=unlocked&&i+1==Save.unlocked&&!completed;

     Rect cardRect=new Rect(x,y,216,140);
     Vector2 mpos=Event.current.mousePosition;
     bool hover=unlocked&&cardRect.Contains(mpos);

     Texture2D ctex=completed?(cardCompleted??cardUnlocked):selected?(cardSelected??cardUnlocked):unlocked?cardUnlocked:cardLocked;
     if(AstralUI.Ready){AstralUI.Card(cardRect,selected||hover,!unlocked);if(completed)AstralUI.Medallion(new Rect(x+182,y+6,28,28),iconStar,true);}
     else if(ctex){
      GUI.color=hover?new Color(1.15f,1.15f,1.15f,1f):unlocked?Color.white:new Color(.75f,.75f,.75f,.85f);
      GUI.DrawTexture(cardRect,ctex,ScaleMode.StretchToFill);
      GUI.color=Color.white;
     }else{
      BoxOutline(cardRect,hover?new Color(.12f,.22f,.28f,.95f):new Color(.04f,.09f,.13f,.85f),unlocked?Accent:new Color(.3f,.35f,.4f),hover?2f:1f);
     }

     if(!unlocked){
      if(iconLock)GUI.DrawTexture(new Rect(x+92,y+32,32,32),iconLock,ScaleMode.ScaleToFit);
      Text(x+10,y+70,196,20,$"CHAPTER {i+1:00}",tinyC);
      Text(x+10,y+94,196,20,"LOCKED",tinyC);
     }else{
      Text(x+14,y+24,188,18,$"CHAPTER {i+1:00}",tinyC);
      Text(x+14,y+44,188,34,Titles[i],center);
      int stars=Save.stars[i];
      if(stars>0&&iconStar){
       float sw=18f,sp=5f;
       float sx=x+(216-(stars*sw+(stars-1)*sp))*0.5f;
       for(int s=0;s<stars;s++)GUI.DrawTexture(new Rect(sx+s*(sw+sp),y+82,sw,sw),iconStar,ScaleMode.ScaleToFit);
      }else{
       Text(x+14,y+82,188,18,"—",tinyC);
      }
      float chBest=Save.best!=null&&i<Save.best.Length?Save.best[i]:0f;
      if(chBest>0f){
       var chMedal=EndgameSystem.MedalFor(i+1,chBest);
       GUI.color=EndgameSystem.MedalColor(chMedal);
       Text(x+10,y+106,196,18,$"{Clock(chBest)} • {EndgameSystem.MedalName(chMedal)}",tinyC);
       GUI.color=Color.white;
      }
      string badge=(Save.noHitChapters!=null&&i<Save.noHitChapters.Length&&Save.noHitChapters[i]?"★NO-HIT ":"")+(Save.fullCollectChapters!=null&&i<Save.fullCollectChapters.Length&&Save.fullCollectChapters[i]?"★100%":"");
      if(badge.Length>0)Text(x+10,y+121,196,16,badge,tinyC);
     }

     if(unlocked&&GUI.Button(cardRect,GUIContent.none,GUIStyle.none)){
      RequestChapter(i+1);
     }
    }
    GUI.enabled=prevEnabled;
    if(MenuButton(new Rect(80,615,150,50),"BACK",iconBack))Screen=GameScreen.Menu;
    if(MenuButton(new Rect(240,615,210,50),"ENDGAME & MEDALS",smallBtn:true,st:tinyC))OpenEndgame(2);
    if(MenuButton(new Rect(460,615,220,50),$"DIFF: {EndgameSystem.DifficultyName(EndgameSystem.EffectiveDifficulty(Save))}",smallBtn:true,st:tinyC)){
     int maxTier=EndgameSystem.IsAscendedUnlocked(Save)?3:2;
     Save.difficultyTier=(Save.difficultyTier+1)%(maxTier+1);
     Persist();Sound("power_select");
    }
    Text(690,620,270,32,atlasPage==0?"CH 01–15":"STORMVEIL + ASTRAL",smallC);
    if(MenuButton(new Rect(970,615,230,50),atlasPage==0?"NEW REALMS  →":"←  FOUR REALMS",iconAtlas,smallBtn:true,st:smallC))atlasPage=1-atlasPage;
    return;
   }

      if(Screen==GameScreen.Settings&&AstralUI.Ready){AstralSanctuary();return;}
      if(Screen==GameScreen.Settings){
    Panel(200,45,880,630);
    LanguageButton();

    Text(240,56,800,40,"Sanctuary & Blessings",titleC);
    if(headerOrnament)GUI.DrawTexture(new Rect(440,96,400,24),headerOrnament,ScaleMode.ScaleToFit);
    if(dividerLine)GUI.DrawTexture(new Rect(240,122,800,12),dividerLine,ScaleMode.StretchToFill);
    else Box(new Rect(240,126,800,2),new Color(Accent.r,Accent.g,Accent.b,.35f));

    Text(240,138,800,24,$"Available:  {Save.coins} Gold   •   {Save.gems} Gems   •   {Save.realmShards} Shards    |    * Recommended",smallC);

    // Recommended next upgrade (cheapest unmaxed track)
    int bestRecTrack = Save.healthRank<3 ? 0 : Save.arsenalRank<3 ? 1 : Save.powerRank<3 ? 2 : Save.aetherRank<3 ? 3 : Save.moxieRank<3 ? 4 : Save.tempoRank<3 ? 5 : Save.windRank<3 ? 6 : -1;
    string recTag(int track)=>track==bestRecTrack?" *":"";

    // Primary Upgrades (Gold) & Wardrobe
    string vitCost=Save.healthRank<3?(50+Save.healthRank*40)+" Gold":"MAXED";
    if(MenuButton(new Rect(240,170,520,44),$"VITALITY {Save.healthRank}/3  |  +{Save.healthRank} HP  |  {vitCost}{recTag(0)}",smallBtn:true,st:smallC)){
     int cost=50+Save.healthRank*40;
     if(Save.healthRank<3){if(Save.coins>=cost){Save.coins-=cost;Save.healthRank++;Persist();Sound("upgrade");}else Sound("power_fail");}
    }
    if(MenuButton(new Rect(770,170,270,44),"TREASURE VAULT",iconVault,smallBtn:true,st:smallC)){showVault=true;vaultState=VaultState.Browse;vaultReturn=GameScreen.Settings;Sound("power_select");}
    if(showVault){VaultView();return;}

    string arsCost=Save.arsenalRank<3?(80+Save.arsenalRank*60)+" Gold":"MAXED";
    if(MenuButton(new Rect(240,222,520,44),$"ARSENAL {Save.arsenalRank}/3  |  +{Save.arsenalRank*8}% DMG  |  {arsCost}{recTag(1)}",smallBtn:true,st:smallC)){
     int cost=80+Save.arsenalRank*60;
     if(Save.arsenalRank<3){if(Save.coins>=cost){Save.coins-=cost;Save.arsenalRank++;Persist();Sound("upgrade");}else Sound("power_fail");}
    }
    if(MenuButton(new Rect(770,222,270,44),$"ARSENAL ({Save.weapons.Count})",iconArsenal,smallBtn:true,st:smallC)){showArsenal=true;arsenalPage=0;arsenalReturn=GameScreen.Settings;Sound("power_select");}
    if(showArsenal){ArsenalView();return;}

    // Divine Blessings (Gems)
    string powCost=Save.powerRank<3?(3+Save.powerRank*2)+" Gems":"MAXED";
    if(MenuButton(new Rect(240,274,520,44),$"POWER {Save.powerRank}/3  |  +{Save.powerRank*20}% POWER  |  {powCost}{recTag(2)}",smallBtn:true,st:smallC)){
     int cost=3+Save.powerRank*2;
     if(Save.powerRank<3){if(Save.gems>=cost){Save.gems-=cost;Save.powerRank++;Persist();Sound("upgrade");}else Sound("power_fail");}
    }
    if(MenuButton(new Rect(770,274,270,44),$"WARDROBE ({Save.skins.Count}/{SkinCatalog.Count})",iconWardrobe,smallBtn:true,st:smallC)){showSkins=true;skinPage=Save.equippedSkin/5;skinReturn=GameScreen.Settings;Sound("power_select");}
    if(showSkins){WardrobeView();return;}

    string aethCost=Save.aetherRank<3?(4+Save.aetherRank*2)+" Gems":"MAXED";
    if(MenuButton(new Rect(240,326,255,44),$"AETHER {Save.aetherRank}/3 | +{Save.aetherRank*25}% | {aethCost}",smallBtn:true,st:tinyC)){
     int cost=4+Save.aetherRank*2;
     if(Save.aetherRank<3){if(Save.gems>=cost){Save.gems-=cost;Save.aetherRank++;Persist();Sound("upgrade");}else Sound("power_fail");}
    }
    string moxCost=Save.moxieRank<3?(5+Save.moxieRank*2)+" Gems":"MAXED";
    if(MenuButton(new Rect(505,326,255,44),$"MOXIE {Save.moxieRank}/3 | +{Save.moxieRank} DASH | {moxCost}",smallBtn:true,st:tinyC)){
     int cost=5+Save.moxieRank*2;
     if(Save.moxieRank<3){if(Save.gems>=cost){Save.gems-=cost;Save.moxieRank++;Persist();Sound("upgrade");}else Sound("power_fail");}
    }
    if(MenuButton(new Rect(770,326,270,44),$"BESTIARY ({Codex.Discovered(Save)}/{Codex.Kinds})",iconBestiary,smallBtn:true,st:smallC)){showCodex=true;codexPage=0;codexReturn=GameScreen.Settings;Sound("power_select");}
    if(showCodex){BestiaryView();return;}

    string tempoCost=Save.tempoRank<3?(5+Save.tempoRank*2)+" Gems":"MAXED";
    if(MenuButton(new Rect(240,378,255,44),$"TEMPO {Save.tempoRank}/3 | +{Save.tempoRank*15}% | {tempoCost}",smallBtn:true,st:tinyC)){
     int cost=5+Save.tempoRank*2;
     if(Save.tempoRank<3){if(Save.gems>=cost){Save.gems-=cost;Save.tempoRank++;Persist();Sound("upgrade");}else Sound("power_fail");}
    }
    string windCost=Save.windRank<3?(7+Save.windRank*3)+" Gems":"MAXED";
    if(MenuButton(new Rect(505,378,255,44),$"REVIVE {Save.windRank}/3 | {Save.windRank} USES | {windCost}",smallBtn:true,st:tinyC)){
     int cost=7+Save.windRank*3;
     if(Save.windRank<3){if(Save.gems>=cost){Save.gems-=cost;Save.windRank++;Persist();Sound("upgrade");}else Sound("power_fail");}
    }
    if(MenuButton(new Rect(770,378,270,44),$"ACHIEVEMENTS ({Codex.UnlockedCount(Save)}/{Codex.All.Length})",iconAchievements,smallBtn:true,st:smallC)){showAchievements=true;achievementsPage=0;achievementsReturn=GameScreen.Settings;Sound("power_select");}
    if(showAchievements){AchievementsView();return;}

    // Audio & Preferences
    if(MenuButton(new Rect(240,420,170,38),"MUSIC: "+(Save.music?"ON":"OFF"),smallBtn:true,st:tinyC)){Save.music=!Save.music;Persist();}
    if(MenuButton(new Rect(420,420,170,38),"SOUND: "+(Save.sound?"ON":"OFF"),smallBtn:true,st:tinyC)){Save.sound=!Save.sound;Persist();}
    if(MenuButton(new Rect(600,420,210,38),"MASTER: "+Mathf.RoundToInt(Save.masterVolume*100f)+"%",smallBtn:true,st:tinyC)){Save.masterVolume=NextVolumeStep(Save.masterVolume);Persist();}
    if(MenuButton(new Rect(820,420,220,38),"AMBIENCE: "+Mathf.RoundToInt(Save.ambienceVolume*100f)+"%",smallBtn:true,st:tinyC)){Save.ambienceVolume=NextVolumeStep(Save.ambienceVolume);Persist();}

    if(MenuButton(new Rect(240,464,195,38),"MUSIC VOL: "+Mathf.RoundToInt(Save.musicVolume*100f)+"%",smallBtn:true,st:tinyC)){Save.musicVolume=NextVolumeStep(Save.musicVolume);Persist();}
    if(MenuButton(new Rect(445,464,195,38),"SFX VOL: "+Mathf.RoundToInt(Save.sfxVolume*100f)+"%",smallBtn:true,st:tinyC)){Save.sfxVolume=NextVolumeStep(Save.sfxVolume);Persist();}
    if(MenuButton(new Rect(650,464,190,38),"HAPTICS: "+(Save.haptics?"ON":"OFF"),smallBtn:true,st:tinyC)){Save.haptics=!Save.haptics;Persist();}
    if(MenuButton(new Rect(850,464,190,38),"LOCK: "+(Save.softLock?"ON":"OFF"),smallBtn:true,st:tinyC)){Save.softLock=!Save.softLock;Persist();}

    if(MenuButton(new Rect(240,508,390,36),"GRAPHICS: "+RealmGraphics.Label,smallBtn:true,st:tinyC)){Save.graphicsTier=((int)RealmGraphics.Current+1)%4;Save.postFx=Save.graphicsTier!=0;RealmGraphics.Apply(Save.graphicsTier);Persist();}
    if(MenuButton(new Rect(650,508,390,36),"SCREEN SHAKE: "+(Save.shake?"ENABLED":"OFF"),smallBtn:true,st:tinyC)){Save.shake=!Save.shake;Persist();}

    if(dividerLine)GUI.DrawTexture(new Rect(240,540,800,10),dividerLine,ScaleMode.StretchToFill);

    if(MenuButton(new Rect(240,558,255,44),"MASTERY & RELICS",iconArsenal,smallBtn:true,st:tinyC))OpenBuild(0);
    if(MenuButton(new Rect(508,558,255,44),"FORGE & LOADOUTS",iconArsenal,smallBtn:true,st:tinyC))OpenBuild(3);
    if(MenuButton(new Rect(776,558,264,44),"LYRA / WAYFINDER",iconAtlas,smallBtn:true,st:tinyC))OpenBuild(2);
    DeveloperModeButton(new Rect(240,620,380,44));
    if(MenuButton(new Rect(660,620,380,44),"BACK",iconBack,smallBtn:true,st:smallC))Screen=GameScreen.Menu;
    return;
   }

   void WardrobeView(){
    if(wardrobePreviewSkin<0)SelectWardrobePreview(Save.equippedSkin);
    Panel(170,32,940,656);
    Text(210,50,860,28,"Wardrobe & Outfits",titleC);
    if(headerOrnament)GUI.DrawTexture(new Rect(440,82,400,12),headerOrnament,ScaleMode.ScaleToFit);
    if(dividerLine)GUI.DrawTexture(new Rect(210,95,860,8),dividerLine,ScaleMode.StretchToFill);
    Text(210,105,860,20,$"Available: {Save.coins} Gold  •  {Save.gems} Gems  •  {Save.sovereignEssence}/100 Sovereign Essence  |  Tap to preview",smallC);

    const int skinsPerPage=5;
    int skinPages=(SkinCatalog.Count+skinsPerPage-1)/skinsPerPage;
    skinPage=Mathf.Clamp(skinPage,0,skinPages-1);
    for(int i=skinPage*skinsPerPage;i<Mathf.Min(SkinCatalog.Count,(skinPage+1)*skinsPerPage);i++){
     var def=SkinCatalog.Get(i);
     bool owned=Save.skins!=null&&Save.skins.Contains(i),eq=Save.equippedSkin==i,selected=wardrobePreviewSkin==i;
     bool isLook=Save.visualSkin==i;
     float ry=128+(i%skinsPerPage)*81;
     MenuCard(new Rect(210,ry,600,76),selected);
     // Preview selection is independent of equipping or spending currency.
     if(GUI.Button(new Rect(218,ry+4,376,68),GUIContent.none,GUIStyle.none)){
      SelectWardrobePreview(i);Sound("power_select");
     }
     Rect slot=new Rect(218,ry+4,68,68);
     BoxOutline(slot,new Color(.03f,.07f,.12f,.95f),selected?MenuGold:MenuBlue,1f);
     var portrait=SkinPortrait(def);
     if(portrait)GUI.DrawTexture(new Rect(slot.x+2,slot.y+2,64,64),portrait,ScaleMode.ScaleToFit,true);
     Text(298,ry+10,290,22,def.Name.ToUpper(),small);
     string sub=SkinCatalog.IsLegendary(def.Id)?$"LEGENDARY • EPIC PITY {Save.sovereignPity}/{ChestSystem.SovereignPityLimit}":(owned?def.Title:$"{def.Title} • {(def.CostGems>0?def.CostGems+" Gems":def.CostCoins+" Gold")}");
     Text(298,ry+36,290,28,sub,tinyC);
     if(eq){
      if(Save.visualSkin>=0){
       if(MenuButton(new Rect(600,ry+14,196,48),"CLEAR LOOK",smallBtn:true,st:tinyC))SetVisualSkin(-1);
      }else Text(626,ry+26,164,24,"EQUIPPED",smallC);
     }else if(owned){
      if(MenuButton(new Rect(600,ry+14,96,48),"EQUIP",smallBtn:true,st:tinyC)){
       SelectWardrobePreview(i);EquipSkin(def.Id);
      }
      if(MenuButton(new Rect(702,ry+14,96,48),isLook?"UNLOOK":"LOOK",primary:isLook,smallBtn:true,st:tinyC)){
       SelectWardrobePreview(i);SetVisualSkin(isLook?-1:i);
      }
     }else if(!SkinCatalog.IsLegendary(def.Id)){
      string price=def.CostGems>0?$"{def.CostGems} GEM":$"{def.CostCoins}G";
      if(MenuButton(new Rect(600,ry+14,112,48),$"BUY ({price})",primary:Save.coins>=def.CostCoins&&Save.gems>=def.CostGems,smallBtn:true,st:tinyC)){
       SelectWardrobePreview(i);BuySkin(def.Id);
      }
      if(MenuButton(new Rect(718,ry+14,80,48),"VAULT",smallBtn:true,st:tinyC)){
       showVault=true;vaultState=VaultState.Browse;vaultReturn=skinReturn;Sound("power_select");
      }
     }else{
      if(Save.sovereignEssence>=ChestSystem.SovereignCraftCost){
       if(MenuButton(new Rect(600,ry+14,196,48),$"CRAFT ({Save.sovereignEssence}/100)",primary:true,smallBtn:true,st:tinyC)){
        SelectWardrobePreview(i);CraftSovereign();
       }
      }else if(MenuButton(new Rect(600,ry+14,196,48),$"EPIC CHEST / {Save.sovereignEssence}%",smallBtn:true,st:tinyC)){
       showVault=true;vaultState=VaultState.Browse;vaultReturn=skinReturn;Sound("power_select");
      }
     }
    }

    if(skinPage>0&&MenuButton(new Rect(210,544,170,48),"PREVIOUS",iconBack,smallBtn:true,st:smallC))skinPage--;
    Text(390,554,240,24,$"PAGE {skinPage+1}/{skinPages}",smallC);
    if(skinPage<skinPages-1&&MenuButton(new Rect(640,544,170,48),"NEXT",iconContinue,smallBtn:true,st:smallC))skinPage++;
    var previewDef=SkinCatalog.Get(wardrobePreviewSkin);
    bool previewOwned=Save.skins!=null&&Save.skins.Contains(wardrobePreviewSkin);
    MenuCard(new Rect(826,128,244,480));
    Text(840,140,216,32,previewDef.Name,smallC);
    Rect previewBox=new Rect(842,174,212,286);
    if(wardrobePreview&&wardrobePreview.Frame&&string.IsNullOrEmpty(wardrobePreview.Error)){
     GUI.DrawTexture(previewBox,wardrobePreview.Frame,ScaleMode.ScaleToFit,true);
     var ev=Event.current;
     if(ev.type==EventType.MouseDrag&&previewBox.Contains(ev.mousePosition)&&ev.button==0){
      wardrobePreview.RotateBy(-ev.delta.x*1.1f);
      ev.Use();
     }
    }else Text(842,264,212,40,wardrobePreview?wardrobePreview.Error:"Loading preview",smallC);
    if(MenuButton(new Rect(842,462,64,28),"↺ -30",smallBtn:true,st:tinyC)&&wardrobePreview){wardrobePreview.RotateBy(-30f);Sound("power_select");}
    if(MenuButton(new Rect(910,462,76,28),"RESET",smallBtn:true,st:tinyC)&&wardrobePreview){wardrobePreview.ResetTurntable();Sound("power_select");}
    if(MenuButton(new Rect(990,462,64,28),"+30 ↻",smallBtn:true,st:tinyC)&&wardrobePreview){wardrobePreview.RotateBy(30f);Sound("power_select");}
    string pStatus=Save.visualSkin==wardrobePreviewSkin?"TRANSMOG LOOK ACTIVE":(Save.equippedSkin==wardrobePreviewSkin?"EQUIPPED":previewOwned?"OUTFIT PREVIEW":"LOCKED OUTFIT PREVIEW");
    Text(840,494,216,20,pStatus,tinyC);
    Text(840,524,216,80,previewDef.StatSummary,tinyC);
    // Full outfit details remain available without compressing the list rows.
    Text(210,616,600,48,previewDef.Description,tinyC);
    if(MenuButton(new Rect(826,620,244,44),skinReturn==GameScreen.Paused?"BACK TO PAUSE":"BACK TO SANCTUARY",iconBack,smallBtn:true,st:smallC)){
     showSkins=false;Sound("power_select");
    }
   }

   void ArsenalView(){
    Panel(200,50,880,625);
    Text(240,66,800,36,$"Arsenal  —  {Save.weapons.Count} Collected",titleC);
    if(headerOrnament)GUI.DrawTexture(new Rect(440,104,400,20),headerOrnament,ScaleMode.ScaleToFit);
    if(dividerLine)GUI.DrawTexture(new Rect(240,126,800,10),dividerLine,ScaleMode.StretchToFill);
    else Box(new Rect(240,132,800,2),new Color(Accent.r,Accent.g,Accent.b,.35f));
    bool fists=Save.equippedWeapon<0;
    if(MenuButton(new Rect(240,138,480,38),fists?"✓ BARE FISTS EQUIPPED":"◄ UNEQUIP  —  fight bare-fisted",smallBtn:true,st:tinyC)){
     if(!fists)UnequipWeapon();else Sound("power_select");
    }
    if(MenuButton(new Rect(730,138,310,38),ArsenalSortLabels[arsenalSortMode%4],smallBtn:true,st:tinyC)){
     arsenalSortMode=(arsenalSortMode+1)%4;arsenalScroll=Vector2.zero;Sound("power_select");
    }
    for(int f=0;f<ArsenalFilterLabels.Length;f++){
     if(MenuButton(new Rect(240+f*162,182,154,32),ArsenalFilterLabels[f],primary:arsenalStyleFilter==f,smallBtn:true,st:tinyC)){
      arsenalStyleFilter=f;arsenalScroll=Vector2.zero;Sound("power_select");
     }
    }
    var filtered=new List<int>(Save.weapons.Count);
    string styleNeed=ArsenalFilterKeys[Mathf.Clamp(arsenalStyleFilter,0,ArsenalFilterKeys.Length-1)];
    for(int i=0;i<Save.weapons.Count;i++){
     int wid=Save.weapons[i];
     if(styleNeed.Length>0&&WeaponCatalog.AttackStyle(WeaponCatalog.Get(wid))!=styleNeed)continue;
     filtered.Add(wid);
    }
    if(arsenalSortMode==1)filtered.Sort((a,b)=>WeaponCatalog.Get(b).Damage.CompareTo(WeaponCatalog.Get(a).Damage));
    else if(arsenalSortMode==2)filtered.Sort((a,b)=>WeaponCatalog.Get(b).Reach.CompareTo(WeaponCatalog.Get(a).Reach));
    else if(arsenalSortMode==3)filtered.Sort((a,b)=>WeaponCatalog.Get(b).Tempo.CompareTo(WeaponCatalog.Get(a).Tempo));
    Rect viewRect=new Rect(236,222,808,376);
    if(filtered.Count==0){
     Text(240,280,800,60,Save.weapons.Count==0?"No weapons collected yet.\nBlades you find in the chapters will wait for you here.":"No collected weapons match this style filter.",smallC);
    }else{
     float contentH=Mathf.Max(viewRect.height,filtered.Count*58f);
     arsenalScroll=GUI.BeginScrollView(viewRect,arsenalScroll,new Rect(0,0,786,contentH));
     for(int k=0;k<filtered.Count;k++){
      int wid=filtered[k];
      var def=WeaponCatalog.Get(wid);
      bool eq=Save.equippedWeapon==wid;
      float ry=k*58f;
      MenuCard(new Rect(4,ry,778,52),eq);
      if(GUI.Button(new Rect(4,ry,778,52),GUIContent.none,GUIStyle.none)){
       if(eq)UnequipWeapon();else EquipWeapon((WeaponId)wid);
      }
      Rect slot=new Rect(14,ry+9,34,34);
      BoxOutline(slot,new Color(.02f,.06f,.10f,.92f),eq?new Color(1f,.85f,.35f):new Color(.38f,.68f,.94f,.6f),1.5f);
      var icon=WeaponIcon(def);
      if(icon)GUI.DrawTexture(new Rect(slot.x+2,slot.y+2,30,30),icon,ScaleMode.ScaleToFit);
      else Text(slot.x,slot.y+8,42,24,"⚔",smallC);
      int effAff=WeaponCatalog.EffectiveAffinity(Save,def);
      string sym=effAff>=0?AccessibilityUi.ElementSymbol(effAff)+" ":"";
      string styleTag=WeaponCatalog.AttackStyle(def).ToUpper();
      Text(58,ry+10,550,18,sym+def.Name.ToUpper()+"  ["+styleTag+"]",center);
      Text(58,ry+30,550,16,$"Damage ×{def.Damage:0.00}   •   Reach ×{def.Reach:0.00}   •   Speed ×{def.Tempo:0.00}",tinyC);
      if(eq){
       GUI.color=new Color(1f,.9f,.35f);
       Text(616,ry+15,156,22,"✓ EQUIPPED",smallC);
       GUI.color=Color.white;
      }else{
       Text(616,ry+15,156,22,"EQUIP",tinyC);
      }
     }
     GUI.EndScrollView();
    }
    Text(240,610,600,46,$"Showing {filtered.Count}/{Save.weapons.Count} weapons  •  Drag scrollbar or wheel to browse",tinyC);
    if(arsenalReturn==GameScreen.Paused){
     if(MenuButton(new Rect(860,610,180,46),"PAUSE",iconBack,smallBtn:true,st:smallC)){showArsenal=false;Sound("power_select");}
    }else if(MenuButton(new Rect(860,610,180,46),"BACK",iconBack,smallBtn:true,st:smallC)){showArsenal=false;Sound("power_select");}
   }

   // Pause / Complete / Defeat Screens
   Panel(320,80,640,Screen==GameScreen.Paused?620:AstralUI.Ready?420:560); // end screens sized to their content

   string heading=Screen==GameScreen.Paused?"A Moment of Rest":Screen==GameScreen.Complete?(Level==25?"The Realms Reconnected":Level==20?"Stormveil Restored!":Level==15?"Beyond the Four Realms":"Chapter Cleared!"):"The Light Remains";
   Text(340,115,600,50,heading,titleC);
   if(headerOrnament)GUI.DrawTexture(new Rect(440,166,400,26),headerOrnament,ScaleMode.ScaleToFit);
   if(dividerLine)GUI.DrawTexture(new Rect(355,196,570,14),dividerLine,ScaleMode.StretchToFill);
   else Box(new Rect(355,200,570,2),new Color(Accent.r,Accent.g,Accent.b,.4f));

   if(Screen==GameScreen.Complete){
    if(iconStar!=null&&EarnedStars>0){
     float sw=40f,sp=14f;
     float sx=640f-(EarnedStars*sw+(EarnedStars-1)*sp)*0.5f;
     for(int s=0;s<EarnedStars;s++)DrawRevealedStar(new Rect(sx+s*(sw+sp),220,sw,sw),s);
    }else{
     Text(355,220,570,36,new string('★',EarnedStars),titleC);
    }
    var medal=EndgameSystem.MedalFor(Level,Elapsed);
    Text(355,270,570,44,$"TRIUMPH!   Elapsed: {Clock(Elapsed)}  [{EndgameSystem.MedalName(medal)}]{(DamageTaken==0?"  ★ NO-HIT":"")}\nRewards: +{Coins+EarnedStars*10} Gold   +{Gems} Gems",smallC);
    if(Level==15||Level==20||Level==25)Text(355,316,570,18,Level==25?"LYRA: The Heart is free. Our people will rebuild together.":Level==15?"LYRA: A new fracture waits above the clouds.":"LYRA: Stormveil is free. The Astral fracture remains.",tinyC);
    if(MenuButton(new Rect(355,340,570,58),Level==Campaign.Chapters?"READ THE EPILOGUE":"NEXT CHAPTER",iconContinue,primary:true)){
     if(Level==Campaign.Chapters)ShowEnding();else LoadLevel(Level+1);
    }
    if(MenuButton(new Rect(355,412,570,52),"MAIN MENU",iconMainMenu)){showArsenal=false;Audio.Suspend(false);Time.timeScale=1;Screen=GameScreen.Menu;}
    if(Trial&&Trial.RelicBanked)Text(355,467,570,25,"Duelist Knot banked. Equip it in Mastery & Relics.",tinyC);
   }else if(Screen==GameScreen.Paused){
    var pausedObjective=GetVerdantGuidance(out var pausedDestination);
    if(World&&!InSanctumHub){
     var pausedMap=new Rect(976,220,282,346);
     if(World.Exploration)DrawExpandedExplorationMap(pausedMap,World.Exploration);
     else if(NavigationRoute.Count>=2)DrawExpandedRouteMap(pausedMap,pausedObjective,pausedDestination);
    }
    Text(355,222,570,34,"Your journey is paused. All progress is safe.",smallC);
    if(MenuButton(new Rect(355,258,570,54),"RESUME JOURNEY",iconResume,primary:true))Resume();
    if(MenuButton(new Rect(355,320,280,44),"ARSENAL",iconArsenal)){showArsenal=true;arsenalPage=0;arsenalReturn=GameScreen.Paused;Sound("power_select");}
    if(MenuButton(new Rect(645,320,280,44),"WARDROBE",iconWardrobe,smallBtn:true,st:smallC)){showSkins=true;skinPage=Save.equippedSkin/5;skinReturn=GameScreen.Paused;Sound("power_select");}
    if(showSkins){WardrobeView();return;}
    if(MenuButton(new Rect(355,372,280,44),"MASTERY & RELICS",iconArsenal,smallBtn:true,st:tinyC))OpenBuild(0);
    if(MenuButton(new Rect(645,372,280,44),"FORGE & LOADOUTS",iconArsenal,smallBtn:true,st:tinyC))OpenBuild(3);
    if(MenuButton(new Rect(355,424,570,44),"TREASURE VAULT & CHESTS",iconVault,smallBtn:true,st:smallC)){showVault=true;vaultState=VaultState.Browse;vaultReturn=GameScreen.Paused;Sound("power_select");}
    if(showVault){VaultView();return;}
    if(MenuButton(new Rect(355,476,280,44),$"BESTIARY ({Codex.Discovered(Save)}/{Codex.Kinds})",iconBestiary,smallBtn:true,st:smallC)){showCodex=true;codexPage=0;codexReturn=GameScreen.Paused;Sound("power_select");}
    if(showCodex){BestiaryView();return;}
    if(MenuButton(new Rect(645,476,280,44),$"ACHIEVEMENTS ({Codex.UnlockedCount(Save)}/{Codex.All.Length})",iconAchievements,smallBtn:true,st:smallC)){showAchievements=true;achievementsPage=0;achievementsReturn=GameScreen.Paused;Sound("power_select");}
    if(showAchievements){AchievementsView();return;}
    if(MenuButton(new Rect(355,528,280,44),"ATLAS",iconAtlas))Screen=GameScreen.Map;
    if(MenuButton(new Rect(645,528,280,44),"RESTART",iconRestart)){if(Rift&&Rift.Active)StartFracturedRift(Rift.Mode,Rift.Mode==RiftMode.Endless?(int?)null:Rift.Seed);else if(Pantheon&&Pantheon.Active)StartPantheon(PantheonBossRush.CurrentVows,Pantheon.RematchIndex);else LoadLevel(Level);}
    if(MenuButton(new Rect(355,580,570,44),"MAIN MENU",iconMainMenu)){showSkins=false;showArsenal=false;showCodex=false;showAchievements=false;showVault=false;showBuild=false;if(Rift&&Rift.Active)Rift.CashOutAndExit(this,GameScreen.Menu);else if(Pantheon&&Pantheon.Active)Pantheon.ExitPantheon(this,GameScreen.Menu);Audio.Suspend(false);Time.timeScale=1;Screen=GameScreen.Menu;}
    DeveloperModeButton(new Rect(355,632,570,42));
    if(showArsenal){ArsenalView();return;}
    return;
   }else{
    if(Rift&&Rift.Active){
     Text(355,222,570,48,$"FALLEN ON RIFT FLOOR {Rift.Floor}\nBanked Loot Ready to Claim: {Rift.BankedShards} Shards • {Rift.BankedGold}G",smallC);
     if(MenuButton(new Rect(355,290,570,56),"CASH OUT LOOT & RETURN",iconMainMenu,primary:true)){Rift.CashOutAndExit(this,GameScreen.Menu);return;}
     if(MenuButton(new Rect(355,360,570,52),"START FRESH RIFT RUN",iconRestart)){var m=Rift.Mode;int? s=m==RiftMode.Endless?(int?)null:Rift.Seed;Rift.CashOutAndExit(this,GameScreen.Menu);StartFracturedRift(m,s);return;}
    }else if(Pantheon&&Pantheon.Active){
     Text(355,222,570,44,$"FALLEN IN THE PANTHEON  (SCORE {Pantheon.Score})",smallC);
     if(MenuButton(new Rect(355,286,570,56),"RETRY PANTHEON",iconRestart,primary:true)){StartPantheon(PantheonBossRush.CurrentVows,Pantheon.RematchIndex);return;}
     if(MenuButton(new Rect(355,356,570,52),"LEAVE PANTHEON",iconMainMenu)){Pantheon.ExitPantheon(this,GameScreen.Menu);return;}
    }else{
     Text(355,222,570,36,"Rise again at your last shrine checkpoint.",smallC);
     if(MenuButton(new Rect(355,280,570,56),"TRY AGAIN",iconResume,primary:true)){Respawn();Resume();}
     if(MenuButton(new Rect(355,348,275,50),"ATLAS",iconAtlas))Screen=GameScreen.Map;
     if(MenuButton(new Rect(650,348,275,50),"RESTART",iconRestart))LoadLevel(Level);
     if(MenuButton(new Rect(355,410,570,50),"MAIN MENU",iconMainMenu))Screen=GameScreen.Menu;
    }
   }
  }
   static readonly string[] TouchButtonLabels={"DODGE","POWER","ATTACK","JUMP","PARRY","SPELL","GRAPPLE","LOCK"};
   void DrawTouchCustomizer(){
    Box(new Rect(0,0,1280,720),new Color(.01f,.02f,.05f,.86f));
    Text(200,18,880,32,"TOUCH HUD CUSTOMIZER — DRAG BUTTONS TO REPOSITION",titleC);
    ApplyTouchCustomization();
    Vector2 stick=TouchRouter.StickCenter();
    BoxOutline(new Rect(stick.x-84,stick.y-84,168,168),new Color(.06f,.14f,.22f,.45f),MenuGold,2f);
    Text(stick.x-60,stick.y-12,120,24,"MOVE STICK",tinyC);
    var ev=Event.current;
    for(int i=0;i<8;i++){
     Rect r=TouchRouter.ActionRect(i);
     bool dragging=hudDragIndex==i;
     BoxOutline(r,dragging?new Color(.18f,.38f,.55f,.85f):new Color(.05f,.12f,.18f,.72f*Save.touchOpacity),dragging?AstralUI.GoldBright:Accent,dragging?2.5f:1.5f);
     Text(r.x,r.center.y-10,r.width,20,TouchButtonLabels[i],tinyC);
     if(ev.type==EventType.MouseDown&&ev.button==0&&r.Contains(ev.mousePosition)){hudDragIndex=i;hudDragStart=ev.mousePosition;ev.Use();}
    }
    if(hudDragIndex>=0){
     if(ev.type==EventType.MouseDrag&&ev.button==0){
      Save.touchOffsetX[hudDragIndex]=Mathf.Clamp(Save.touchOffsetX[hudDragIndex]+ev.delta.x,-240f,240f);
      Save.touchOffsetY[hudDragIndex]=Mathf.Clamp(Save.touchOffsetY[hudDragIndex]+ev.delta.y,-220f,180f);
      ApplyTouchCustomization();
      ev.Use();
     }else if(ev.type==EventType.MouseUp){hudDragIndex=-1;Persist();}
    }
    Panel(300,240,680,220);
    Text(324,254,632,24,$"Scale {Mathf.RoundToInt(Save.touchScale*100f)}%   •   Opacity {Mathf.RoundToInt(Save.touchOpacity*100f)}%   •   Handedness: {(Save.leftHandedHud?"LEFT":"RIGHT")}",smallC);
    if(MenuButton(new Rect(324,292,150,42),"SCALE -",smallBtn:true,st:tinyC)){Save.touchScale=Mathf.Clamp(Save.touchScale-.1f,.8f,1.3f);ApplyTouchCustomization();Persist();Sound("power_select");}
    if(MenuButton(new Rect(484,292,150,42),"SCALE +",smallBtn:true,st:tinyC)){Save.touchScale=Mathf.Clamp(Save.touchScale+.1f,.8f,1.3f);ApplyTouchCustomization();Persist();Sound("power_select");}
    if(MenuButton(new Rect(646,292,150,42),"OPACITY -",smallBtn:true,st:tinyC)){Save.touchOpacity=Mathf.Clamp(Save.touchOpacity-.15f,.4f,1f);ApplyTouchCustomization();Persist();Sound("power_select");}
    if(MenuButton(new Rect(806,292,150,42),"OPACITY +",smallBtn:true,st:tinyC)){Save.touchOpacity=Mathf.Clamp(Save.touchOpacity+.15f,.4f,1f);ApplyTouchCustomization();Persist();Sound("power_select");}
    if(MenuButton(new Rect(324,348,200,44),"HAND: "+(Save.leftHandedHud?"LEFT":"RIGHT"),smallBtn:true,st:tinyC)){Save.leftHandedHud=!Save.leftHandedHud;ApplyTouchCustomization();Persist();Sound("power_select");}
    if(MenuButton(new Rect(540,348,200,44),"RESET LAYOUT",smallBtn:true,st:tinyC)){
     Save.touchScale=1f;Save.touchOpacity=1f;Save.leftHandedHud=false;
     Array.Clear(Save.touchOffsetX,0,8);Array.Clear(Save.touchOffsetY,0,8);
     TouchRouter.ResetLayout();ApplyTouchCustomization();Persist();Sound("power_select");
    }
    if(MenuButton(new Rect(756,348,200,44),"DONE",primary:true,smallBtn:true,st:smallC)){hudDragIndex=-1;showTouchCustomizer=false;Persist();Sound("power_select");}
   }
   // Circular action button drawn over the TouchRouter.ActionRect hitbox.
   void RoundButton(Rect r,Texture2D tex,string name,string sub,bool primary=false,bool pressed=false){
    if(tex){
     Rect drawRect=r;
     if(pressed){
      float pad=r.width*0.035f;
      drawRect=new Rect(r.x+pad,r.y+pad,r.width-pad*2,r.height-pad*2);
      GUI.color=new Color(1.15f,1.15f,1.15f,1f);
     }else{
      GUI.color=Color.white;
     }
     GUI.DrawTexture(drawRect,tex);
     GUI.color=Color.white;
     var actionStyle=actionStyles[primary?1:0];
     if(actionStyle==null){actionStyle=actionStyles[primary?1:0]=new GUIStyle(center){font=fantasyButton,fontSize=primary?23:14,wordWrap=false,alignment=TextAnchor.MiddleCenter};actionStyle.normal.textColor=new Color(1f,.94f,.79f);}
     Rect nameRect=new Rect(drawRect.x+drawRect.width*.1f,drawRect.y+drawRect.height*.55f,drawRect.width*.8f,drawRect.height*.17f);
     GameLanguage.Label(nameRect,name,FitText(actionStyle,nameRect,name));
     if(sub.Length>0){
      // Keep the whole hint above the bottom jewel and within the circle's
      // narrower lower chord, including when the pressed artwork shrinks.
      var hintStyle=hintStyles[primary?1:0]??=new GUIStyle(tinyC){fontSize=primary?10:9,wordWrap=true,alignment=TextAnchor.MiddleCenter,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
      Rect hintRect=new Rect(drawRect.x+drawRect.width*.27f,drawRect.y+drawRect.height*.71f,drawRect.width*.46f,drawRect.height*.18f);
      string hint=GameLanguage.IsArabic?(primary?"اضغط مطولا\nللهجوم المشحون":"مطولا"):sub;
      GameLanguage.Label(hintRect,hint,hintStyle);
     }
     return;
    }
    GUI.color=new Color(Accent.r,Accent.g,Accent.b,primary?.95f:.7f);
    GUI.DrawTexture(r,circleRing);
    GUI.color=new Color(.02f,.05f,.09f,primary?.62f:.5f);
    GUI.DrawTexture(r,circleFill);
    if(primary){
     GUI.color=new Color(Accent.r,Accent.g,Accent.b,.28f);
     GUI.DrawTexture(new Rect(r.x+r.width*.08f,r.y+r.height*.08f,r.width*.84f,r.height*.84f),circleRing);
    }
    GUI.color=Color.white;
    GameLanguage.Label(new Rect(r.x,r.y+r.height*(primary?.16f:.26f),r.width,r.height*.38f),name,primary?big:center);
    if(sub.Length>0)GameLanguage.Label(new Rect(r.x,r.y+r.height*(primary?.58f:.6f),r.width,r.height*.26f),sub,tinyC);
   }
   Texture2D WeaponIcon(WeaponDefinition def){
    if(string.IsNullOrEmpty(def.Resource))return null;
    string key=def.Resource.Substring(def.Resource.LastIndexOf('/')+1);
    if(iconCache.TryGetValue(key,out var tex))return tex;
    tex=Resources.Load<Texture2D>("Weapons/Icons/"+key);
    iconCache[key]=tex;return tex;
   }
   Texture2D SkinPortrait(SkinDefinition def){
    string key="skin:"+def.PrefabName;
    if(iconCache.TryGetValue(key,out var tex))return tex;
    string path=def.Id==SkinId.Wanderer?"UI/Portraits/UI_Avatar_Aster_HP_Headshot":"Characters/Icons/"+def.PrefabName;
    tex=Resources.Load<Texture2D>(path);
    iconCache[key]=tex;return tex;
   }

  int TotalStars(){int n=0;foreach(int s in Save.stars)n+=s;return n;}

   void BestiaryView(){
    Panel(180,36,920,648);
    Text(220,48,500,28,codexTab==0?$"Bestiary  —  {Codex.Discovered(Save)}/{Codex.Kinds}":$"Chronicle Archive  —  {ChronicleArchive.Discovered(Save)}/{ChronicleArchive.Count}",titleC);
    if(MenuButton(new Rect(720,46,166,34),$"BESTIARY ({Codex.Discovered(Save)})",primary:codexTab==0,smallBtn:true,st:tinyC)){codexTab=0;codexPage=0;Sound("power_select");}
    if(MenuButton(new Rect(894,46,166,34),$"CHRONICLE ({ChronicleArchive.Discovered(Save)})",primary:codexTab==1,smallBtn:true,st:tinyC)){codexTab=1;codexPage=0;Sound("power_select");}
    if(headerOrnament)GUI.DrawTexture(new Rect(440,84,400,12),headerOrnament,ScaleMode.ScaleToFit);
    if(dividerLine)GUI.DrawTexture(new Rect(220,102,840,6),dividerLine,ScaleMode.StretchToFill);
    else Box(new Rect(220,98,840,2),new Color(Accent.r,Accent.g,Accent.b,.35f));

    if(codexTab==1){
     Text(220,112,840,18,"Recovered realm records, observatory logs, and guardian chronicles.",smallC);
     int cPerPage=4;
     int cPages=(ChronicleArchive.Count+cPerPage-1)/cPerPage;
     codexPage=Mathf.Clamp(codexPage,0,cPages-1);
     for(int i=0;i<cPerPage;i++){
      int cid=codexPage*cPerPage+i;if(cid>=ChronicleArchive.Count)break;
      var ce=ChronicleArchive.Entries[cid];
      bool unlocked=ChronicleArchive.Has(Save,cid);
      float ry=138+i*112;
      MenuCard(new Rect(220,ry,840,104),unlocked);
      Text(238,ry+10,560,22,unlocked?$"{ce.Title.ToUpper()}  •  {ce.RealmName.ToUpper()}":"???  [UNDISCOVERED RECORD]",small);
      Text(790,ry+10,250,20,unlocked?ce.Speaker.ToUpper():"LOCKED",tinyC);
      GUI.color=unlocked?Color.white:new Color(.55f,.6f,.68f);
      Text(238,ry+38,804,58,unlocked?ce.Body:"Explore optional secrets, dungeons, observatories and guardian encounters to unlock this record.",tinyC);
      GUI.color=Color.white;
     }
     if(cPages>1){
      if(codexPage>0&&MenuButton(new Rect(220,600,160,44),"PREV",iconBack,smallBtn:true,st:smallC)){codexPage--;Sound("power_select");}
      Text(420,600,240,44,$"PAGE {codexPage+1}/{cPages}",smallC);
      if(codexPage<cPages-1&&MenuButton(new Rect(680,600,160,44),"NEXT",iconContinue,smallBtn:true,st:smallC)){codexPage++;Sound("power_select");}
     }
     if(MenuButton(new Rect(860,600,200,44),codexReturn==GameScreen.Paused?"PAUSE":"SANCTUARY",iconBack,smallBtn:true,st:smallC)){
      showCodex=false;Sound("power_select");
     }
     return;
    }

    Text(220,112,840,18,$"Total Slain: {Codex.TotalKills(Save)}    |    Guardians Felled: {Save.bossKills}",smallC);

    int perPage=5;
    int pages=(Codex.Kinds+perPage-1)/perPage;
    codexPage=Mathf.Clamp(codexPage,0,pages-1);

    for(int i=0;i<perPage;i++){
     int idx=codexPage*perPage+i;if(idx>=Codex.Kinds)break;
     var entry=Codex.Entries[idx];
     int kills=Save.bestiary!=null&&idx<Save.bestiary.Length?Save.bestiary[idx]:0;
     bool seen=kills>0;
     bool boss=Codex.IsBoss(idx);
     float ry=134+i*90;

     Color border=boss?(seen?new Color(1f,.85f,.35f,.9f):new Color(.6f,.5f,.2f,.6f)):(seen?new Color(.38f,.68f,.94f,.7f):new Color(.3f,.35f,.42f,.6f));
     MenuCard(new Rect(220,ry,840,84),boss&&seen);

     Rect slot=new Rect(228,ry+6,72,72);
     BoxOutline(slot,new Color(.03f,.07f,.12f,.95f),border,1.5f);
     var badge=boss?iconAchievements:seen?iconBestiary:iconLock;
     if(badge)GUI.DrawTexture(new Rect(slot.x+16,slot.y+16,40,40),badge,ScaleMode.ScaleToFit);

     if(seen){
      GUI.color=boss?new Color(1f,.92f,.45f):Color.white;
      Text(312,ry+12,430,18,entry.Name.ToUpper()+(boss?"  [GUARDIAN]":""),small);
      GUI.color=new Color(.38f,.68f,.94f);
      Text(312,ry+32,430,16,$"Habitat: {entry.Habitat}    •    Slain: {kills}",tinyC);
      GUI.color=Color.white;
      Text(312,ry+50,430,28,entry.Behavior,tinyC);

      // Weakness badge on the right
      int weakElem=Enemy.WeaknessOf(idx);
      Color elemCol=weakElem==0?new Color(1f,.55f,.2f):weakElem==1?new Color(.35f,.85f,1f):new Color(.4f,1f,.6f);
      GUI.color=elemCol;
      Box(new Rect(750,ry+24,140,32),new Color(elemCol.r*.25f,elemCol.g*.25f,elemCol.b*.25f,.8f));
      BoxOutline(new Rect(750,ry+24,140,32),new Color(0,0,0,0),elemCol,1.2f);
      Text(750,ry+30,140,20,$"WEAK: {Codex.Weakness(idx).ToUpper()}",smallC);
      GUI.color=Color.white;
     }else{
      GUI.color=new Color(.6f,.65f,.7f);
      Text(312,ry+12,520,18,"???  [UNDISCOVERED]",small);
      Text(312,ry+32,520,16,$"Habitat: {entry.Habitat}",tinyC);
      GUI.color=new Color(.5f,.55f,.6f);
      Text(312,ry+50,520,28,"Encounter and defeat this creature in the realms to unlock lore and elemental weaknesses.",tinyC);
      GUI.color=Color.white;
     }
    }

    if(pages>1){
     if(codexPage>0&&MenuButton(new Rect(220,600,160,44),"PREV",iconBack,smallBtn:true,st:smallC)){codexPage--;Sound("power_select");}
     Text(420,600,240,44,$"PAGE {codexPage+1}/{pages}",smallC);
     if(codexPage<pages-1&&MenuButton(new Rect(680,600,160,44),"NEXT",iconContinue,smallBtn:true,st:smallC)){codexPage++;Sound("power_select");}
    }

    if(MenuButton(new Rect(860,600,200,44),codexReturn==GameScreen.Paused?"PAUSE":"SANCTUARY",iconBack,smallBtn:true,st:smallC)){
     showCodex=false;Sound("power_select");
    }
   }

   void AchievementsView(){
    Panel(180,36,920,648);
    int unlocked=Codex.UnlockedCount(Save);
    Text(220,54,840,28,$"Achievements  —  {unlocked}/{Codex.All.Length} Complete",titleC);
    if(headerOrnament)GUI.DrawTexture(new Rect(440,84,400,12),headerOrnament,ScaleMode.ScaleToFit);
    if(dividerLine)GUI.DrawTexture(new Rect(220,102,840,6),dividerLine,ScaleMode.StretchToFill);
    else Box(new Rect(220,98,840,2),new Color(Accent.r,Accent.g,Accent.b,.35f));

    Text(220,112,840,18,"Accomplish milestones to earn Gold and Gems for your journey.",smallC);

    int perPage=5;
    int pages=(Codex.All.Length+perPage-1)/perPage;
    achievementsPage=Mathf.Clamp(achievementsPage,0,pages-1);

    for(int i=0;i<perPage;i++){
     int idx=achievementsPage*perPage+i;if(idx>=Codex.All.Length)break;
     var ach=Codex.All[idx];
     bool done=Save.achievements!=null&&Save.achievements.Contains(ach.Id);
     int cur=ach.Value(Save);
     float ry=134+i*90;

     Color border=done?new Color(1f,.85f,.35f,.9f):new Color(.35f,.4f,.5f,.6f);
     MenuCard(new Rect(220,ry,840,84),done);

     Rect slot=new Rect(228,ry+6,72,72);
     BoxOutline(slot,new Color(.03f,.07f,.12f,.95f),border,1.5f);
     Texture2D achievementIcon=done?iconAchievements:iconStar;
     GUI.color=done?new Color(1f,.9f,.35f):new Color(.6f,.65f,.7f);
     if(achievementIcon)GUI.DrawTexture(new Rect(slot.x+16,slot.y+16,40,40),achievementIcon,ScaleMode.ScaleToFit);
     GUI.color=Color.white;

     Text(312,ry+12,430,18,ach.Title.ToUpper(),small);
     GUI.color=new Color(.75f,.8f,.85f);
     Text(312,ry+32,430,18,ach.Description,tinyC);
     GUI.color=Color.white;

     // Progress bar
     float pct=Mathf.Clamp01((float)cur/Mathf.Max(1,ach.Target));
     Rect barBg=new Rect(312,ry+58,320,10);
     Box(barBg,new Color(.08f,.12f,.18f,.9f));
     if(pct>0f)Box(new Rect(barBg.x,barBg.y,barBg.width*pct,barBg.height),done?new Color(1f,.85f,.3f):new Color(.38f,.68f,.94f));
     BoxOutline(barBg,new Color(0,0,0,0),new Color(.3f,.35f,.45f,.6f),1f);
     Text(642,ry+54,90,18,$"{cur}/{ach.Target}",tinyC);

     // Status / Rewards on right
     if(done){
      GUI.color=new Color(1f,.9f,.35f);
      Box(new Rect(750,ry+24,140,32),new Color(.25f,.20f,.05f,.8f));
      BoxOutline(new Rect(750,ry+24,140,32),new Color(0,0,0,0),new Color(1f,.85f,.35f),1.5f);
      Text(750,ry+30,140,20,"✓ COMPLETED",smallC);
      GUI.color=Color.white;
     }else{
      string rew=(ach.RewardGold>0?$"{ach.RewardGold} Gold ":"")+(ach.RewardGems>0?$"{ach.RewardGems} Gems":"");
      GUI.color=new Color(.4f,.9f,1f);
      Text(750,ry+30,140,20,rew,smallC);
      GUI.color=Color.white;
     }
    }

    if(pages>1){
     if(achievementsPage>0&&MenuButton(new Rect(220,600,160,44),"PREV",iconBack,smallBtn:true,st:smallC)){achievementsPage--;Sound("power_select");}
     Text(420,600,240,44,$"PAGE {achievementsPage+1}/{pages}",smallC);
     if(achievementsPage<pages-1&&MenuButton(new Rect(680,600,160,44),"NEXT",iconContinue,smallBtn:true,st:smallC)){achievementsPage++;Sound("power_select");}
    }

    if(MenuButton(new Rect(860,600,200,44),achievementsReturn==GameScreen.Paused?"PAUSE":"SANCTUARY",iconBack,smallBtn:true,st:smallC)){
     showAchievements=false;Sound("power_select");
    }
   }


   void VaultView(){
    Panel(160,36,960,648);
    Text(200,54,880,28,"Treasure Vault & Chests",titleC);
    if(headerOrnament)GUI.DrawTexture(new Rect(440,84,400,12),headerOrnament,ScaleMode.ScaleToFit);
    if(dividerLine)GUI.DrawTexture(new Rect(200,102,880,6),dividerLine,ScaleMode.StretchToFill);
    else Box(new Rect(200,98,880,2),new Color(Accent.r,Accent.g,Accent.b,.35f));

    Text(200,112,880,18,$"Treasury: {Save.coins} Gold • {Save.gems} Gems • {Save.realmShards} Shards • {Save.sovereignEssence}/100 Essence  |  Weapons: {Save.weapons.Count}/{WeaponCatalog.MaxId+1} • Outfits: {Save.skins.Count}/{SkinCatalog.Count}",smallC);

    if(showDropRates){
     Rect modal=new Rect(320,130,640,468);
     BoxOutline(modal,new Color(.04f,.08f,.12f,.98f),Accent,2f);
     Text(340,146,600,28,"CHEST PROBABILITIES & PITY RULES",titleC);
     Text(360,184,560,18,"• NORMAL CHEST (150 Gold or Free via Ad):",small);
     Text(380,206,540,18,"- 65% Common Resources (50-150 Gold, 1-2 Gems)",tinyC);
     Text(380,224,540,18,"- 35% Standard Weapons (Non-Special)",tinyC);

     Text(360,252,560,18,$"• GOLDEN CHEST (600 Gold or 10 Gems) — Rare Pity at {ChestSystem.GoldenPityLimit}:",small);
     Text(380,274,540,18,"- 30% Rich Resources (200-450 Gold, 3-6 Gems)",tinyC);
     Text(380,292,540,18,"- 50% Standard Weapons",tinyC);
     Text(380,310,540,18,"- 20% RARE SPECIAL-HOLD WEAPONS (Pity guarantees Rare+ at pull 5)",tinyC);

     Text(360,338,560,18,$"• EPIC CHEST (35 Gems) — +{ChestSystem.EpicChestEssence} Sovereign Essence/pull:",small);
     Text(380,360,540,18,"- 15% Stash (500-1000 Gold, 8-15 Gems) / 35% Standard / 35% Rare",tinyC);
     Text(380,378,540,18,"- OUTFITS: 14.5% Epic + 0.5% Legendary",tinyC);
     Text(380,396,540,18,$"- PITY: Epic Outfit guaranteed by {ChestSystem.EpicPityLimit}; Sovereign by {ChestSystem.SovereignPityLimit} (or craft at 100 Essence)",tinyC);

     Text(360,428,560,54,"★ DUPLICATE PROTECTION: Already owned weapons & outfits automatically convert into compensatory Gold, Gems & Realm Shards so every pull advances your Forge.",tinyC);

     if(MenuButton(new Rect(540,518,200,44),"CLOSE",iconClose,smallBtn:true,st:smallC)){showDropRates=false;Sound("power_select");}
     return;
    }

    if(vaultState==VaultState.Opening){
     Rect box=new Rect(420,200,440,280);
     float pulse=1f+.04f*Mathf.Sin(Time.unscaledTime*12f);
     BoxOutline(box,new Color(.03f,.07f,.12f,.96f),Color.Lerp(Accent,Color.white,.4f*pulse),2.5f);
     Text(440,240,400,36,"UNLOCKING CHEST...",titleC);
     float pct=Mathf.Clamp01(vaultAnimTimer/0.7f);
     Rect barBg=new Rect(480,300,320,16);
     Box(barBg,new Color(.08f,.12f,.18f,.9f));
     Box(new Rect(barBg.x,barBg.y,barBg.width*(1f-pct),barBg.height),new Color(1f,.85f,.3f));
     BoxOutline(barBg,Color.clear,Accent,1f);
     Text(440,336,400,24,$"Time remaining: {Mathf.Max(0f,.7f-vaultAnimTimer):0.0}s",tinyC);
     return;
    }

    if(vaultState==VaultState.Revealed&&currentChestReward!=null){
     Rect rev=new Rect(340,130,600,460);
     Color rBorder=currentChestReward.Rarity==RewardRarity.Legendary?new Color(1f,.70f,.20f):currentChestReward.Rarity==RewardRarity.Epic?new Color(.82f,.45f,1f):currentChestReward.Rarity==RewardRarity.Rare?new Color(1f,.85f,.35f):new Color(.38f,.68f,.94f);
     BoxOutline(rev,new Color(.03f,.06f,.10f,.98f),rBorder,2.5f);

     string rarTag=currentChestReward.Rarity==RewardRarity.Legendary?"✦ LEGENDARY OUTFIT ✦":currentChestReward.Rarity==RewardRarity.Epic?"✦ EPIC REWARD ✦":currentChestReward.Rarity==RewardRarity.Rare?"★ RARE REWARD ★":"• COMMON REWARD •";
     GUI.color=rBorder;
     Text(360,146,560,26,rarTag,smallC);
     GUI.color=Color.white;

     Rect iconBox=new Rect(580,182,120,120);
     BoxOutline(iconBox,new Color(.05f,.10f,.16f,.9f),rBorder,1.5f);
     DrawRareRewardReveal(new Vector2(640,242));
     if(currentChestReward.Type==ChestRewardType.Weapon){
      var wdef=WeaponCatalog.Get(currentChestReward.Weapon);
      var wicon=WeaponIcon(wdef);
      if(wicon)GUI.DrawTexture(new Rect(iconBox.x+10,iconBox.y+10,100,100),wicon,ScaleMode.ScaleToFit);
      else Text(iconBox.x,iconBox.y+42,120,36,"⚔",big);
     }else if(currentChestReward.Type==ChestRewardType.Skin){
      var sdef=SkinCatalog.Get((int)currentChestReward.Skin);
      var sportrait=SkinPortrait(sdef);
      if(sportrait)GUI.DrawTexture(new Rect(iconBox.x+6,iconBox.y+6,108,108),sportrait,ScaleMode.ScaleToFit);
      else Text(iconBox.x,iconBox.y+42,120,36,"👑",big);
     }else{
      if(iconGem&&currentChestReward.Gems>0)GUI.DrawTexture(new Rect(iconBox.x+36,iconBox.y+36,48,48),iconGem,ScaleMode.ScaleToFit);
      else if(iconCoin)GUI.DrawTexture(new Rect(iconBox.x+36,iconBox.y+36,48,48),iconCoin,ScaleMode.ScaleToFit);
      else Text(iconBox.x,iconBox.y+42,120,36,"💎",big);
     }

     Text(360,314,560,28,currentChestReward.Title.ToUpper(),center);
     GUI.color=new Color(.8f,.88f,.95f);
     Text(360,344,560,24,currentChestReward.Subtitle,smallC);
     GUI.color=Color.white;

     if(currentChestReward.IsDuplicate){
      GUI.color=new Color(1f,.85f,.35f);
      string shardTxt=currentChestReward.Shards>0?$"  +{currentChestReward.Shards} Shards":"";
      Text(360,378,560,22,$"DUPLICATE CONVERTED: +{currentChestReward.Gold} Gold  +{currentChestReward.Gems} Gems{shardTxt}",tinyC);
      GUI.color=Color.white;
     }else if(currentChestReward.Shards>0||currentChestReward.Essence>0){
      GUI.color=new Color(.78f,.85f,1f);
      string bonusTxt=(currentChestReward.Shards>0?$"+{currentChestReward.Shards} Shards  ":"")+(currentChestReward.Essence>0?$"+{currentChestReward.Essence} Sovereign Essence":"");
      Text(360,378,560,22,bonusTxt,tinyC);
      GUI.color=Color.white;
     }

     if(!currentChestReward.IsDuplicate&&currentChestReward.Type==ChestRewardType.Weapon){
      if(MenuButton(new Rect(420,418,440,44),$"EQUIP {currentChestReward.Title.ToUpper()} NOW",iconArsenal,smallBtn:true,st:smallC)){
       EquipWeapon(currentChestReward.Weapon);vaultState=VaultState.Browse;Sound("power_select");
      }
     }else if(!currentChestReward.IsDuplicate&&currentChestReward.Type==ChestRewardType.Skin){
      if(MenuButton(new Rect(420,418,440,44),$"EQUIP {currentChestReward.Title.ToUpper()} NOW",smallBtn:true,st:smallC)){
       EquipSkin(currentChestReward.Skin);vaultState=VaultState.Browse;Sound("power_select");
      }
     }

     if(MenuButton(new Rect(500,476,280,44),"CONTINUE",iconContinue,smallBtn:true,st:smallC)){
      vaultState=VaultState.Browse;Sound("power_select");
     }
     return;
    }

    float cy=136f,cw=284f,ch=426f;

    // Card 1: Normal Chest
    Rect c1=new Rect(200,cy,cw,ch);
    BoxOutline(c1,new Color(.03f,.07f,.11f,.92f),new Color(.55f,.65f,.75f,.8f),1.5f);
    Text(c1.x+10,c1.y+14,cw-20,24,"NORMAL CHEST",center);
    Text(c1.x+10,c1.y+38,cw-20,18,"Iron & Bronze Cache",tinyC);
    DrawVaultChest(c1,chestNormal);
    Text(c1.x+14,c1.y+164,cw-28,20,"• 65% Common Resources",tinyC);
    Text(c1.x+14,c1.y+186,cw-28,20,"• 35% Standard Weapons",tinyC);
    Text(c1.x+14,c1.y+208,cw-28,20,"• Duplicate Gold + Shards",tinyC);

    bool canNorm=ChestSystem.CanOpen(ChestType.Normal,Save);
    GUI.color=canNorm?Color.white:new Color(1f,.45f,.45f);
    if(MenuButton(new Rect(c1.x+22,c1.y+252,cw-44,46),$"OPEN: {ChestSystem.NormalGoldCost} GOLD",smallBtn:true,st:smallC)){
     if(canNorm){ChestSystem.DeductCost(ChestType.Normal,Save);StartOpeningChest(ChestType.Normal);}
     else Sound("power_fail");
    }
    GUI.color=new Color(.38f,.68f,.94f);
    if(MenuButton(new Rect(c1.x+22,c1.y+308,cw-44,46),"WATCH AD (FREE)",iconContinue,smallBtn:true,st:smallC)){
     RewardedAdManager.ShowRewardedAd(()=>{StartOpeningChest(ChestType.Normal);});
    }
    GUI.color=Color.white;

    // Card 2: Golden Chest
    Rect c2=new Rect(500,cy,cw,ch);
    BoxOutline(c2,new Color(.07f,.05f,.02f,.92f),new Color(1f,.82f,.3f,.95f),1.8f);
    GUI.color=new Color(1f,.9f,.45f);
    Text(c2.x+10,c2.y+14,cw-20,24,"GOLDEN CHEST",center);
    GUI.color=Color.white;
    Text(c2.x+10,c2.y+38,cw-20,18,"Gilded Sunscar Vault",tinyC);
    DrawVaultChest(c2,chestGolden);
    Text(c2.x+14,c2.y+164,cw-28,20,"• 30% Rich Resources",tinyC);
    Text(c2.x+14,c2.y+186,cw-28,20,"• 50% Standard Weapons",tinyC);
    GUI.color=new Color(1f,.88f,.45f);
    Text(c2.x+14,c2.y+208,cw-28,20,"• 20% RARE (Pity 5) + Shards",tinyC);
    GUI.color=Color.white;

    bool canGoldCoins=ChestSystem.CanOpen(ChestType.Golden,Save,false);
    GUI.color=canGoldCoins?Color.white:new Color(1f,.45f,.45f);
    if(MenuButton(new Rect(c2.x+22,c2.y+252,cw-44,46),$"OPEN: {ChestSystem.GoldenGoldCost} GOLD",smallBtn:true,st:smallC)){
     if(canGoldCoins){ChestSystem.DeductCost(ChestType.Golden,Save,false);StartOpeningChest(ChestType.Golden);}
     else Sound("power_fail");
    }
    bool canGoldGems=ChestSystem.CanOpen(ChestType.Golden,Save,true);
    GUI.color=canGoldGems?Color.white:new Color(1f,.45f,.45f);
    if(MenuButton(new Rect(c2.x+22,c2.y+308,cw-44,46),$"OPEN: {ChestSystem.GoldenGemCost} GEMS",smallBtn:true,st:smallC)){
     if(canGoldGems){ChestSystem.DeductCost(ChestType.Golden,Save,true);StartOpeningChest(ChestType.Golden);}
     else Sound("power_fail");
    }
    GUI.color=Color.white;

    // Card 3: Epic Chest
    Rect c3=new Rect(800,cy,cw,ch);
    BoxOutline(c3,new Color(.08f,.03f,.12f,.94f),new Color(.82f,.45f,1f,.95f),2f);
    GUI.color=new Color(.88f,.6f,1f);
    Text(c3.x+10,c3.y+14,cw-20,24,"EPIC CHEST",center);
    GUI.color=Color.white;
    Text(c3.x+10,c3.y+38,cw-20,18,"Astral Mythic Coffer",tinyC);
    DrawVaultChest(c3,chestEpic);
    Text(c3.x+14,c3.y+164,cw-28,20,"• 35% Special-Hold Weapons",tinyC);
    GUI.color=new Color(.88f,.6f,1f);
    Text(c3.x+14,c3.y+186,cw-28,20,"• +5 Essence • Outfit Pity 10/25",tinyC);
    GUI.color=Color.white;
    Text(c3.x+14,c3.y+208,cw-28,20,"• 35% Weapons / 15% Stash",tinyC);

    bool canEpic=ChestSystem.CanOpen(ChestType.Epic,Save);
    GUI.color=canEpic?Color.white:new Color(1f,.45f,.45f);
    if(MenuButton(new Rect(c3.x+22,c3.y+278,cw-44,52),$"OPEN: {ChestSystem.EpicGemCost} GEMS",smallBtn:true,st:smallC)){
     if(canEpic){ChestSystem.DeductCost(ChestType.Epic,Save);StartOpeningChest(ChestType.Epic);}
     else Sound("power_fail");
    }
    GUI.color=Color.white;

    Text(200,572,880,18,$"Vault Pity:  Golden Rare {Save.goldenPity}/{ChestSystem.GoldenPityLimit}   •   Epic Outfit {Save.epicPity}/{ChestSystem.EpicPityLimit}   •   Aether Sovereign {Save.sovereignPity}/{ChestSystem.SovereignPityLimit}",tinyC);
    if(MenuButton(new Rect(200,598,220,42),"PROBABILITIES",smallBtn:true,st:smallC)){showDropRates=true;Sound("power_select");}
    if(MenuButton(new Rect(864,598,220,42),vaultReturn==GameScreen.Paused?"PAUSE":"SANCTUARY",iconBack,smallBtn:true,st:smallC)){showVault=false;Sound("power_select");}
   }

   void DrawVaultChest(Rect card,Texture2D artwork){
    // All three tiers share one art area, scale and baseline.
    Rect artArea=new Rect(card.x+42,card.y+62,200,96);
    if(artwork)GUI.DrawTexture(artArea,artwork,ScaleMode.ScaleToFit);
    else if(iconVault)GUI.DrawTexture(artArea,iconVault,ScaleMode.ScaleToFit);
   }

   // Animate generated artwork in menu coordinates; unscaled time also works while paused.
   bool HasRareItemReveal()=>currentChestReward!=null&&!currentChestReward.IsDuplicate
    &&currentChestReward.Type!=ChestRewardType.Resources&&currentChestReward.Rarity>=RewardRarity.Rare;
   void DrawRareRewardReveal(Vector2 origin){
    if(!HasRareItemReveal()||!rewardHalo)return;
    float age=Mathf.Max(0f,Time.unscaledTime-rewardRevealStarted);
    bool epic=currentChestReward.Rarity>=RewardRarity.Epic;
    float duration=epic?2.8f:2.1f;
    if(age>=duration)return;
    float phase=Mathf.Clamp01(age/duration);
    float fade=Mathf.SmoothStep(0f,1f,age/.16f)*(1f-Mathf.SmoothStep(.55f,1f,phase));
    Color priorColor=GUI.color;Matrix4x4 priorMatrix=GUI.matrix;
    Color tint=epic?new Color(.80f,.53f,1f):new Color(1f,.83f,.37f);
    // Wide, shallow halo keeps the burst clear of the title and reward buttons.
    float size=Mathf.Lerp(150f,epic?230f:210f,1f-Mathf.Pow(1f-phase,3f));
    GUI.color=new Color(tint.r,tint.g,tint.b,fade*.95f);
    GUI.DrawTexture(new Rect(origin.x-size/2,origin.y-64,size,128),rewardHalo,ScaleMode.StretchToFill);
    if(iconStar){
     int count=epic?16:10;
     for(int i=0;i<count;i++){
      float angle=(i*360f/count+age*(epic?22f:12f))*Mathf.Deg2Rad;
      float radius=76f+phase*(epic?48f:32f);
      Vector2 point=origin+new Vector2(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius*.47f);
      float sparkle=(i%3==0?12f:8f)*(1f-phase*.45f);
      GUI.color=new Color(1f,epic?.8f:.94f,epic?1f:.62f,fade);
      GUIUtility.RotateAroundPivot(age*45f+i*24f,point);
      GUI.DrawTexture(new Rect(point.x-sparkle/2,point.y-sparkle/2,sparkle,sparkle),iconStar,ScaleMode.ScaleToFit);
      GUI.matrix=priorMatrix;
     }
    }
    GUI.matrix=priorMatrix;GUI.color=priorColor;
   }

   void RequestNewJourney(){
    if(Save.unlocked<=1&&TotalStars()==0&&Save.coins==0&&Save.gems==0&&(Save.weapons==null||Save.weapons.Count==0)){
     Save=new Progress();Save.equippedWeapon=-1;Persist();Sound("upgrade");RequestChapter(1);return;
    }
    confirmNewJourney=true;Sound("power_select");
   }
   void NewJourneyConfirmView(){
    Box(new Rect(0,0,1280,720),new Color(.01f,.025f,.045f,.92f));
    Panel(340,180,600,340);
    Text(370,216,540,44,"START A NEW JOURNEY?",titleC);
    Text(370,280,540,70,"Your current progress, weapons, outfits and upgrades will be reset.",smallC);
    if(MenuButton(new Rect(390,384,230,54),"RESET & START",primary:true)){confirmNewJourney=false;Save=new Progress();Save.equippedWeapon=-1;Persist();Sound("upgrade");RequestChapter(1);}
    if(MenuButton(new Rect(660,384,230,54),"CANCEL")){confirmNewJourney=false;Sound("power_select");}
   }
   void StartOpeningChest(ChestType type){
    openingChestType=type;
    vaultState=VaultState.Opening;
    vaultAnimTimer=0f;
    currentChestReward=ChestSystem.Open(type,Save);
    Codex.Dirty=true;
    Persist();
    Sound("power_select");
   }

 }
}
