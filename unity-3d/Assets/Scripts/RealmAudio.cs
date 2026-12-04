using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // Adaptive Audio Engine 2.0: 3-layer stems (Explore/Combat/Climax), SFX-over-Music ducking,
 // Pause/Low-HP low-pass filtering, 8-voice 3D spatial pool, per-realm ambience & surface footsteps.
 public sealed class RealmAudio:MonoBehaviour {
  public enum MusicLayer { Explore, Combat, Climax }
  public enum FootstepSurface { Grass, Stone, Sand, Snow, Wood, Crystal }

  readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
  readonly Dictionary<string,float> lastPlayed=new Dictionary<string,float>();
  readonly AudioSource[] voices=new AudioSource[12];
  readonly int[] priorities=new int[12];
  readonly AudioSource[] spatialVoices=new AudioSource[8];
  readonly int[] spatialPriorities=new int[8];
  readonly System.Random variation=new System.Random();

  AudioSource front,back,combatDeck,climaxDeck,ambienceDeck;
  AudioLowPassFilter frontFilter,backFilter,combatFilter,climaxFilter,ambienceFilter;
  string track;float blend=1f,frontStart,backStart;bool suspended;
  float duckTarget=1f,duckHoldUntil,forcedCombat=-1f,forcedClimax=-1f,forcedUntil;
  RealmGame game;

  static AudioClip combatStemClip,climaxStemClip;
  static readonly AudioClip[] ambientClips=new AudioClip[6];
  static readonly AudioClip[] footstepClips=new AudioClip[6];

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetAudioStatics(){
   combatStemClip=null;climaxStemClip=null;
   for(int i=0;i<ambientClips.Length;i++)ambientClips[i]=null;
   for(int i=0;i<footstepClips.Length;i++)footstepClips[i]=null;
  }

  public int ActiveVoices { get {int count=0;foreach(var voice in voices)if(voice&&voice.isPlaying)count++;return count;} }
  public int SpatialPoolSize=>spatialVoices.Length;
  public int ActiveSpatialVoices { get {int count=0;foreach(var sv in spatialVoices)if(sv&&sv.isPlaying)count++;return count;} }
  public string CurrentTrack=>track;
  public MusicLayer ActiveLayer {get;private set;}=MusicLayer.Explore;
  public float CombatIntensity {get;private set;}
  public float ClimaxIntensity {get;private set;}
  public float LowPassCutoff {get;private set;}=22000f;
  public float DuckFactor {get;private set;}=1f;
  public int CurrentAmbienceRealm {get;private set;}=-1;

  AudioSource CreateMusicDeck(string deckName,out AudioLowPassFilter filter){
   var go=new GameObject(deckName);
   go.transform.SetParent(transform,false);
   var src=go.AddComponent<AudioSource>();
   src.playOnAwake=false;src.loop=true;src.volume=0f;src.spatialBlend=0f;
   filter=go.AddComponent<AudioLowPassFilter>();
   filter.cutoffFrequency=22000f;
   filter.lowpassResonanceQ=1f;
   return src;
  }

  public void Initialize(RealmGame owner){
   game=owner;
   if(owner.Music){owner.Music.Stop();owner.Music.enabled=false;}
   front=CreateMusicDeck("AudioDeck_Front",out frontFilter);
   back=CreateMusicDeck("AudioDeck_Back",out backFilter);
   combatDeck=CreateMusicDeck("AudioDeck_CombatStem",out combatFilter);
   climaxDeck=CreateMusicDeck("AudioDeck_ClimaxStem",out climaxFilter);
   ambienceDeck=CreateMusicDeck("AudioDeck_Ambience",out ambienceFilter);
   owner.Music=front;

   for(int i=0;i<voices.Length;i++){
    voices[i]=gameObject.AddComponent<AudioSource>();
    voices[i].playOnAwake=false;voices[i].spatialBlend=0f;
   }
   for(int i=0;i<spatialVoices.Length;i++){
    var go=new GameObject("SpatialVoice_"+i);
    go.transform.SetParent(transform,false);
    var sv=go.AddComponent<AudioSource>();
    sv.playOnAwake=false;sv.spatialBlend=1f;
    sv.rolloffMode=AudioRolloffMode.Logarithmic;
    sv.dopplerLevel=0f;sv.spread=25f;sv.minDistance=3f;sv.maxDistance=18f;
    spatialVoices[i]=sv;
   }
   EnsureMusicStems();
  }

  void EnsureMusicStems(){
   if(!combatStemClip)combatStemClip=BuildCombatStem();
   if(!climaxStemClip)climaxStemClip=BuildClimaxStem();
   if(combatDeck&&combatDeck.clip!=combatStemClip){combatDeck.clip=combatStemClip;combatDeck.Play();}
   if(climaxDeck&&climaxDeck.clip!=climaxStemClip){climaxDeck.clip=climaxStemClip;climaxDeck.Play();}
  }

  // Clean-room SFX groups under Resources/Audio (all 51 clips procedurally synthesized for commercial release).
  static readonly Dictionary<string,string[]> Groups=new Dictionary<string,string[]>{
   {"sfx_attack_slash_1",new[]{"sfx_attack_slash_1","Combat/combat_sword_slash_04"}},{"sfx_attack_slash_2",new[]{"sfx_attack_slash_2","Combat/combat_sword_slash_04"}},{"sfx_attack_slash_3",new[]{"sfx_attack_slash_3","Combat/combat_sword_slash_04"}},
   {"sfx_attack_chop_1",new[]{"sfx_attack_chop_1","Combat/combat_sword_slash_04"}},{"sfx_attack_chop_2",new[]{"sfx_attack_chop_2","Combat/combat_sword_slash_04"}},{"sfx_attack_chop_3",new[]{"sfx_attack_chop_3","Combat/combat_sword_slash_04"}},
   {"sfx_sword_slash",new[]{"sfx_sword_slash","Combat/combat_sword_slash_04"}},
   {"sfx_impact",new[]{"sfx_impact","Combat/combat_sword_hit_monster_01"}},
   {"sfx_blade",new[]{"sfx_blade","Combat/combat_sword_spar_01","Combat/combat_sword_spar_02"}},
   {"sfx_parry_clang",new[]{"Enemies/Skeletons/skel_shield_block_a","Enemies/Skeletons/skel_shield_block_b","Enemies/Skeletons/skel_shield_block_c"}},
   {"sfx_ember_cast",new[]{"Magic/magic_fireball_launch_01"}},{"sfx_frost_cast",new[]{"Magic/magic_ice_storm_01","Magic/magic_ice_storm_02"}},{"sfx_gale_cast",new[]{"Magic/magic_wind_cast_01"}},
   {"sfx_trap_fire",new[]{"Magic/magic_fire_ignite_01"}},{"sfx_trap_frost",new[]{"Magic/magic_ice_storm_01"}},{"sfx_astral_pulse",new[]{"Magic/magic_burst_01"}},
   {"sfx_checkpoint",new[]{"Magic/magic_portal_soft_01"}},{"sfx_upgrade",new[]{"Magic/magic_shimmer_elegant_01"}},{"sfx_weapon_pickup",new[]{"Magic/magic_shimmer_pickup_01"}},{"sfx_discover",new[]{"Magic/magic_reveal_epic_02"}},
   {"sfx_trap_dart",new[]{"sfx_trap_dart","Traps/trap_dart_fire_a","Traps/trap_dart_fire_b","Traps/trap_dart_fire_c"}},
   {"sfx_trap_boulder",new[]{"sfx_trap_boulder","Traps/trap_boulder_release_a","Traps/trap_boulder_release_b","Traps/trap_boulder_release_c"}},
   {"sfx_trap_spikes",new[]{"sfx_trap_spikes","Traps/trap_spike_extend_a","Traps/trap_spike_extend_b","Traps/trap_spike_extend_c"}},
   {"sfx_trap_warning",new[]{"sfx_trap_warning","Traps/trap_telegraph_a","Traps/trap_telegraph_b","Traps/trap_telegraph_c"}},
   {"sfx_enemy_defeat",new[]{"sfx_enemy_defeat","Enemies/Monster/enemy_defeat_01","Enemies/Monster/enemy_defeat_02","Enemies/Monster/enemy_defeat_03"}},
   {"sfx_enemy_warning_goblin",new[]{"Enemies/Goblin/goblin_laugh_01","Enemies/Goblin/goblin_laugh_02","Enemies/Goblin/goblin_scream_01","Enemies/Goblin/goblin_scream_02"}},
   {"sfx_enemy_defeat_goblin",new[]{"Enemies/Goblin/goblin_scream_03","Enemies/Goblin/goblin_scream_04"}},
   {"sfx_enemy_warning_skeleton",new[]{"Enemies/Skeletons/skel_alert_a","Enemies/Skeletons/skel_alert_b","Enemies/Skeletons/skel_alert_c"}},
   {"sfx_enemy_defeat_skeleton",new[]{"Enemies/Skeletons/skel_death_collapse_a","Enemies/Skeletons/skel_death_collapse_b","Enemies/Skeletons/skel_death_collapse_c","Enemies/Skeletons/skel_undead_death_01"}},
   {"sfx_enemy_hurt_skeleton",new[]{"Enemies/Skeletons/skel_hurt_a","Enemies/Skeletons/skel_hurt_b","Enemies/Skeletons/skel_hurt_c"}},
   {"sfx_enemy_warning_monster",new[]{"Enemies/Monster/monster_growl_guttural_01","Enemies/Monster/monster_growl_guttural_02","Enemies/Monster/monster_mini_roar_01"}},
  };
  readonly Dictionary<string,AudioClip[]> groupClips=new Dictionary<string,AudioClip[]>();readonly Dictionary<string,int> lastPick=new Dictionary<string,int>();
  public static IEnumerable<string> GroupKeys=>Groups.Keys;public static int GroupSize(string key)=>Groups[key].Length;
  public AudioClip[] GroupClips(string key){
   if(groupClips.TryGetValue(key,out var set))return set;
   var list=new List<AudioClip>();foreach(var p in Groups[key]){var c=Resources.Load<AudioClip>("Audio/"+p);if(c)list.Add(c);}
   set=list.ToArray();groupClips[key]=set;return set;
  }
  AudioClip Pick(string key){
   var set=GroupClips(key);if(set.Length==0)return null;if(set.Length==1)return set[0];
   int i;if(lastPick.TryGetValue(key,out int last)){i=variation.Next(set.Length-1);if(i>=last)i++;}else i=variation.Next(set.Length);lastPick[key]=i;return set[i];
  }
  AudioClip Clip(string key){
   if(Groups.ContainsKey(key)){var picked=Pick(key);if(picked)return picked;}
   if(key=="sfx_boss")key="sfx_trap_crush";
   if(key=="sfx_boss_roar")key+="_"+(game&&game.Realm==3?21:8+(game?game.Realm:0));
   if(!clips.TryGetValue(key,out var clip)){
    if(key=="sfx_boss"||key=="sfx_boss_roar"||key.StartsWith("sfx_boss_roar_")){
     int r=game?game.Realm:0;
     string[] roars=new[]{"guardian_heartwood","guardian_sunscar","guardian_whiteout","guardian_warden","guardian_tempest","guardian_astral"};
     if(key.StartsWith("sfx_boss_roar_")&&int.TryParse(key.Substring("sfx_boss_roar_".Length),out int kind)){
      string[] byKind=new string[32];
      byKind[8]="guardian_heartwood";byKind[9]="guardian_sunscar";byKind[10]="guardian_whiteout";byKind[21]="guardian_warden";byKind[28]="guardian_tempest";byKind[31]="guardian_astral";
      if(kind>=0&&kind<byKind.Length&&byKind[kind]!=null)clip=Resources.Load<AudioClip>("Audio/sfx_"+byKind[kind]);
     }
     if(!clip&&r>=0&&r<roars.Length)clip=Resources.Load<AudioClip>("Audio/sfx_"+roars[r]);
     if(!clip)clip=Resources.Load<AudioClip>("Audio/sfx_boss");
    }else{
     clip=Resources.Load<AudioClip>("Audio/"+key);
     if(!clip&&key=="sfx_weapon")clip=Resources.Load<AudioClip>("Audio/sfx_weapon_pickup");
     if(!clip&&key=="sfx_upgrade")clip=Resources.Load<AudioClip>("Audio/sfx_weapon_pickup");
     if(!clip&&key=="verdant_theme")clip=Resources.Load<AudioClip>("Audio/verdant_realm_theme");
     if(!clip&&key=="desert_exploration_theme")clip=Resources.Load<AudioClip>("Audio/sunscar_realm_theme");
     if(!clip&&key=="frozen_exploration_theme")clip=Resources.Load<AudioClip>("Audio/whiteout_realm_theme");
     if(!clip&&key=="emberfall_exploration_theme")clip=Resources.Load<AudioClip>("Audio/lava_realm_theme");
     if(!clip&&key=="lava_realm_theme")clip=Resources.Load<AudioClip>("Audio/emberfall_exploration_theme");
     if(!clip&&key=="boss_battle_theme")clip=Resources.Load<AudioClip>("Audio/boss_fight_theme");
    }
    clips[key]=clip;
   }
   return clip;
  }

  float MasterScale=>game&&game.Save!=null?Mathf.Clamp01(game.Save.masterVolume):1f;
  float MusicScale=>MasterScale*(game&&game.Save!=null?Mathf.Clamp01(game.Save.musicVolume):1f);
  float SfxScale=>MasterScale*(game&&game.Save!=null?Mathf.Clamp01(game.Save.sfxVolume):1f);
  float AmbienceScale=>MasterScale*(game&&game.Save!=null?Mathf.Clamp01(game.Save.ambienceVolume):1f);

  public void Duck(float depth=.52f,float hold=.45f){
   duckTarget=Mathf.Min(duckTarget,Mathf.Clamp(depth,.2f,1f));
   duckHoldUntil=Mathf.Max(duckHoldUntil,Time.unscaledTime+hold);
   DuckFactor=Mathf.Min(DuckFactor,duckTarget);
  }

  public void ForceLayerIntensityForTest(float combat,float climax,float seconds=2f){
   forcedCombat=Mathf.Clamp01(combat);
   forcedClimax=Mathf.Clamp01(climax);
   forcedUntil=Time.unscaledTime+seconds;
  }

  public void SetTrack(string key){
   if(track==key)return;
   var clip=Clip(key);if(!clip)return;
   track=key;var previous=front;front=back;back=previous;
   var prevF=frontFilter;frontFilter=backFilter;backFilter=prevF;
   if(game)game.Music=front;
   backStart=back.volume;frontStart=0;front.Stop();front.clip=clip;front.volume=0;blend=0;
   front.mute=game&&game.Save!=null&&!game.Save.music;
   front.Play();
  }

  public void SetRealmAmbience(int realm){
   int r=Mathf.Clamp(realm,0,5);
   if(CurrentAmbienceRealm==r&&ambienceDeck&&ambienceDeck.clip)return;
   CurrentAmbienceRealm=r;
   if(!ambienceDeck)return;
   var clip=GetAmbientClip(r);
   ambienceDeck.clip=clip;
   ambienceDeck.volume=0f;
   if(clip&&!ambienceDeck.isPlaying)ambienceDeck.Play();
  }

  public void Suspend(bool value){
   if(suspended==value)return;suspended=value;
   if(value){
    foreach(var voice in voices)if(voice)voice.Pause();
    foreach(var sv in spatialVoices)if(sv)sv.Pause();
   }else{
    foreach(var voice in voices)if(voice)voice.UnPause();
    foreach(var sv in spatialVoices)if(sv)sv.UnPause();
   }
  }

  static bool ShouldDuck(string name)=>name.StartsWith("boss_roar")||name=="boss"||name=="parry_clang"||name=="complete"||name=="level_clear"||name=="discover"||name=="upgrade"||name=="astral_pulse";

  public void Play(string name,float volumeScale=1f,float pitchMul=1f){
   if(!game||!game.Save.sound||SfxScale<=.001f)return;
   float now=Time.unscaledTime;
   bool frequent=name=="step"||name=="step2"||name=="coin"||name=="impact"||name.StartsWith("enemy_warning");
   float spacing=name.StartsWith("trap_")?0.18f:name.StartsWith("enemy_warning")?0.18f:name=="step"||name=="step2"?0.12f:frequent?0.055f:0.025f;
   if(name.StartsWith("enemy_warning")){
    int activeWarn=0;
    for(int w=0;w<voices.Length;w++)if(voices[w].isPlaying&&priorities[w]==1)activeWarn++;
    if(activeWarn>=1)return;
   }
   if(lastPlayed.TryGetValue(name,out float last)&&now-last<spacing)return;
   var clip=Clip("sfx_"+name);if(!clip)return;lastPlayed[name]=now;
   if(ShouldDuck(name))Duck(name.StartsWith("boss")?.45f:.58f,.45f);
   int priority=name=="hurt"||name=="defeat"||name=="complete"||name=="checkpoint"||name=="upgrade"||name.StartsWith("boss")||name=="weapon_pickup"?3:frequent?1:2;
   int slot=-1;
   for(int i=0;i<voices.Length;i++)if(!voices[i].isPlaying){slot=i;break;}
   if(slot<0){for(int i=0;i<voices.Length;i++)if(priorities[i]<priority&&(slot<0||priorities[i]<priorities[slot]))slot=i;}
   if(slot<0)return;
   var voice=voices[slot];voice.Stop();voice.clip=clip;priorities[slot]=priority;
   bool vary=name.StartsWith("attack_")||name.StartsWith("trap_")||frequent||name=="blade"||name=="sword_slash"||name=="punch"||name=="enemy_dash"||name.StartsWith("enemy_defeat")||name.StartsWith("enemy_hurt")||name=="parry_clang"||name=="player_dash";
   voice.pitch=(vary?.94f+(float)variation.NextDouble()*.12f:1f)*pitchMul;
   float baseVol=(name.StartsWith("boss")?.85f:(name=="step"||name=="step2")?.32f:name.StartsWith("enemy_warning")?.42f:priority==3?.78f:.62f)*(vary?.92f+(float)variation.NextDouble()*.08f:1f);
   voice.volume=Mathf.Clamp01(baseVol*volumeScale*SfxScale);
   voice.priority=priority==3?48:priority==2?96:160;voice.Play();
  }

  // True 3D positional playback using dedicated spatial voices (spatialBlend = 1.0, Logarithmic rolloff).
  public void PlaySpatial(string name,Vector3 worldPos,float minDistance=3f,float maxDistance=15f,float volumeMul=1f,float pitchMul=1f){
   if(!game||!game.Save.sound||SfxScale<=.001f)return;
   var player=game.Player;
   Vector3 listener=player?player.transform.position:(Camera.main?Camera.main.transform.position:Vector3.zero);
   float dist=Vector3.Distance(worldPos,listener);
   if(dist>=maxDistance)return;
   var clip=Clip("sfx_"+name);if(!clip)return;
   int priority=name.StartsWith("boss")||name=="parry_clang"?3:name.StartsWith("trap_")?2:1;
   int slot=-1;
   for(int i=0;i<spatialVoices.Length;i++)if(spatialVoices[i]&&!spatialVoices[i].isPlaying){slot=i;break;}
   if(slot<0){for(int i=0;i<spatialVoices.Length;i++)if(spatialPriorities[i]<=priority){slot=i;break;}}
   if(slot<0)return;
   if(ShouldDuck(name))Duck(.55f,.4f);
   var sv=spatialVoices[slot];sv.Stop();
   sv.transform.position=worldPos;
   sv.minDistance=Mathf.Max(.5f,minDistance);
   sv.maxDistance=Mathf.Max(minDistance+1f,maxDistance);
   sv.clip=clip;sv.mute=!game.Save.sound;
   sv.pitch=(.95f+(float)variation.NextDouble()*.10f)*pitchMul;
   sv.volume=Mathf.Clamp01(.72f*volumeMul*SfxScale);
   sv.priority=priority==3?48:priority==2?96:144;
   spatialPriorities[slot]=priority;
   sv.Play();
   AccessibilityUi.ReportSoundCue(worldPos,name);
  }

  public void PlayFootstep(FootstepSurface surface,bool alt){
   if(!game||!game.Save.sound||SfxScale<=.001f)return;
   float now=Time.unscaledTime;
   string key="footstep_"+surface;
   if(lastPlayed.TryGetValue(key,out float last)&&now-last<.11f)return;
   lastPlayed[key]=now;
   var clip=GetFootstepClip(surface);
   if(!clip)return;
   int slot=-1;
   for(int i=0;i<voices.Length;i++)if(!voices[i].isPlaying){slot=i;break;}
   if(slot<0){for(int i=0;i<voices.Length;i++)if(priorities[i]<=1){slot=i;break;}}
   if(slot<0)return;
   var v=voices[slot];v.Stop();v.clip=clip;priorities[slot]=1;
   float surfVol=surface==FootstepSurface.Wood?.38f:surface==FootstepSurface.Crystal?.34f:surface==FootstepSurface.Grass?.24f:.30f;
   float surfPitch=alt?1.04f:.96f;
   v.pitch=surfPitch*(.96f+(float)variation.NextDouble()*.08f);
   v.volume=Mathf.Clamp01(surfVol*SfxScale);
   v.priority=176;v.Play();
  }

  public AudioClip GetFootstepClip(FootstepSurface surface)=>EnsureFootstepClip((int)surface);
  public AudioClip GetAmbientClip(int realm)=>EnsureAmbientClip(Mathf.Clamp(realm,0,5));
  public AudioClip GetClip(string key)=>Clip(key);
  public static float BossPitch(int kind)=>kind==8?.85f:kind==9?.95f:kind==10?1.1f:kind==21?.8f:1f;
  public void ClearRunSounds(){
   foreach(var voice in voices)if(voice)voice.Stop();
   foreach(var sv in spatialVoices)if(sv)sv.Stop();
   lastPlayed.Clear();
  }

  void EvaluateLayers(out float combatTarget,out float climaxTarget){
   if(forcedUntil>Time.unscaledTime&&forcedCombat>=0f){
    combatTarget=forcedCombat;climaxTarget=Mathf.Max(0f,forcedClimax);return;
   }
   forcedCombat=-1f;forcedClimax=-1f;
   combatTarget=0f;climaxTarget=0f;
   if(!game||game.Screen!=GameScreen.Playing)return;
   if(CombatStyle.Points>0f||(game.World&&game.World.IsBoss))combatTarget=1f;
   else if(game.Player){
    Vector3 p=game.Player.transform.position;
    for(int i=0;i<game.Enemies.Count;i++){
     var e=game.Enemies[i];
     if(e&&e.Health>0&&e.gameObject.activeInHierarchy&&(e.transform.position-p).sqrMagnitude<18f*18f){combatTarget=1f;break;}
    }
   }
   if(CombatStyle.RankIndex>=4)climaxTarget=1f;
   else{
    for(int i=0;i<game.Enemies.Count;i++){
     var e=game.Enemies[i];
     if(e&&e.Boss&&e.Health>0&&(e.BossPhase>=2||e.Health<e.MaxHealth*.5f)){climaxTarget=1f;combatTarget=1f;break;}
    }
   }
  }

  void Update(){
   if(!game)return;
   bool pause=game.Screen==GameScreen.Paused;
   Suspend(pause);

   if(game.Screen==GameScreen.Playing&&CurrentAmbienceRealm!=game.Realm)SetRealmAmbience(game.Realm);

   float udt=Time.unscaledDeltaTime;
   if(Time.unscaledTime>=duckHoldUntil)duckTarget=1f;
   DuckFactor=Mathf.MoveTowards(DuckFactor,duckTarget,udt*(DuckFactor>duckTarget?3.5f:.85f));

   bool lowHp=game.Screen==GameScreen.Playing&&game.Player&&game.Player.Health>0&&(float)game.Player.Health/Mathf.Max(1,game.Player.MaxHealth)<.25f;
   float targetCutoff=pause?850f:lowHp?(1450f+250f*Mathf.Sin(Time.unscaledTime*4.5f)):22000f;
   LowPassCutoff=Mathf.MoveTowards(LowPassCutoff,targetCutoff,udt*(targetCutoff<LowPassCutoff?38000f:26000f));

   if(frontFilter)frontFilter.cutoffFrequency=LowPassCutoff;
   if(backFilter)backFilter.cutoffFrequency=LowPassCutoff;
   if(combatFilter)combatFilter.cutoffFrequency=LowPassCutoff;
   if(climaxFilter)climaxFilter.cutoffFrequency=LowPassCutoff;
   if(ambienceFilter)ambienceFilter.cutoffFrequency=pause?900f:22000f;

   EvaluateLayers(out float combatTarget,out float climaxTarget);
   CombatIntensity=Mathf.MoveTowards(CombatIntensity,combatTarget,udt*1.2f);
   ClimaxIntensity=Mathf.MoveTowards(ClimaxIntensity,climaxTarget,udt*1.0f);
   ActiveLayer=ClimaxIntensity>=.45f?MusicLayer.Climax:CombatIntensity>=.35f?MusicLayer.Combat:MusicLayer.Explore;

   bool musicMuted=!game.Save.music||MusicScale<=.001f;
   bool soundMuted=!game.Save.sound||SfxScale<=.001f;
   if(front)front.mute=musicMuted;
   if(back)back.mute=musicMuted;
   if(combatDeck)combatDeck.mute=musicMuted;
   if(climaxDeck)climaxDeck.mute=musicMuted;
   if(ambienceDeck)ambienceDeck.mute=!game.Save.sound||AmbienceScale<=.001f;
   foreach(var voice in voices)if(voice)voice.mute=soundMuted;
   foreach(var sv in spatialVoices)if(sv)sv.mute=soundMuted;

   blend=Mathf.MoveTowards(blend,1f,udt/1.2f);
   float t=blend*blend*(3f-2f*blend);
   float baseVol=(game.Screen==GameScreen.Playing?.24f:.18f)*(game.Screen==GameScreen.Playing?1f+.24f*CombatStyle.MusicIntensity:1f);
   if(pause)baseVol*=.55f;
   if(game.Screen==GameScreen.Defeated||game.Screen==GameScreen.Complete)baseVol=.11f;
   float finalMusic=baseVol*MusicScale*DuckFactor;

   if(front){
    front.pitch=Mathf.MoveTowards(front.pitch,game.Screen==GameScreen.Playing?1f+.035f*CombatStyle.MusicIntensity:1f,udt*.15f);
    front.volume=Mathf.Lerp(frontStart,finalMusic,t);
   }
   if(back){
    back.volume=backStart*(1f-t)*MusicScale*DuckFactor;
    if(blend>=1f&&back.isPlaying)back.Stop();
   }
   if(combatDeck)combatDeck.volume=MusicScale*DuckFactor*(pause?.06f:.12f)*CombatIntensity;
   if(climaxDeck)climaxDeck.volume=MusicScale*DuckFactor*(pause?.06f:.14f)*ClimaxIntensity;
   if(ambienceDeck)ambienceDeck.volume=AmbienceScale*DuckFactor*(game.Screen==GameScreen.Playing?.16f:.08f);
  }

  // ---- Clean-Room Procedural Audio Buffers (Stems, Realm Ambience, Surface Footsteps) ----

  static AudioClip BuildCombatStem(){
   const int sr=22050;const int len=sr*4;var data=new float[len];
   for(int i=0;i<len;i++){
    float t=(float)i/sr;
    float beatPos=(t*2f)%1f; // 120 BPM quarter pulse
    float drumEnv=Mathf.Exp(-beatPos*11f);
    float sub=Mathf.Sin(2f*Mathf.PI*(55f-22f*beatPos)*t)*drumEnv*.55f;
    float subTick=((t*4f)%1f);
    float tick=Mathf.Exp(-subTick*28f)*Mathf.Sin(2f*Mathf.PI*220f*t)*.14f;
    data[i]=Mathf.Clamp(sub+tick,-.9f,.9f);
   }
   var c=AudioClip.Create("CombatStem",len,1,sr,false);c.SetData(data,0);return c;
  }

  static AudioClip BuildClimaxStem(){
   const int sr=22050;const int len=sr*4;var data=new float[len];
   for(int i=0;i<len;i++){
    float t=(float)i/sr;
    float env8=Mathf.Exp(-((t*4f)%1f)*9f);
    float bass=Mathf.Sin(2f*Mathf.PI*110f*t)*env8*.34f;
    float fifth=Mathf.Sin(2f*Mathf.PI*165f*t)*.18f;
    float octave=Mathf.Sin(2f*Mathf.PI*330f*t)*(.10f+.08f*Mathf.Sin(2f*Mathf.PI*.5f*t));
    float loopFade=Mathf.Sin(Mathf.Clamp01(t/.05f)*Mathf.PI*.5f)*Mathf.Sin(Mathf.Clamp01((4f-t)/.05f)*Mathf.PI*.5f);
    data[i]=Mathf.Clamp((bass+fifth+octave)*loopFade,-.9f,.9f);
   }
   var c=AudioClip.Create("ClimaxStem",len,1,sr,false);c.SetData(data,0);return c;
  }

  static AudioClip EnsureAmbientClip(int realm){
   if(ambientClips[realm])return ambientClips[realm];
   const int sr=22050;const float secs=4f;int len=(int)(sr*secs);
   var data=new float[len];
   float lp1=0f,lp2=0f;
   uint seed=(uint)(7919*(realm+1));
   for(int i=0;i<len;i++){
    seed=seed*1664525u+1013904223u;
    float white=((seed>>8)&0xFFFF)/32768f-1f;
    float t=(float)i/sr;
    float fade=Mathf.Sin(Mathf.Clamp01(t/.08f)*Mathf.PI*.5f)*Mathf.Sin(Mathf.Clamp01((secs-t)/.08f)*Mathf.PI*.5f);
    float s=0f;
    switch(realm){
     case 0: // Verdant: soft breeze + gentle birdsong chirps
      lp1+=.02f*(white-lp1);
      float chirpEnv=Mathf.Exp(-Mathf.Pow(((t%2f)-.65f)*16f,2f))+Mathf.Exp(-Mathf.Pow(((t%2f)-.88f)*20f,2f));
      s=lp1*.38f+Mathf.Sin(2f*Mathf.PI*(1850f+320f*Mathf.Sin(t*14f))*t)*chirpEnv*.09f;
      break;
     case 1: // Sunscar: warm howling desert wind
      lp1+=.045f*(white-lp1);lp2+=.008f*(white-lp2);
      s=(lp1*(.35f+.25f*Mathf.Sin(2f*Mathf.PI*.25f*t))+lp2*.4f)*.65f;
      break;
     case 2: // Frozen: crisp blizzard wind + icy shimmer
      lp1+=.06f*(white-lp1);
      s=lp1*(.32f+.2f*Mathf.Sin(2f*Mathf.PI*.5f*t))+Mathf.Sin(2f*Mathf.PI*1318f*t)*(.03f+.02f*Mathf.Sin(t*3f));
      break;
     case 3: // Emberfall: deep volcanic sub-rumble + soft crackles
      lp1+=.012f*(white-lp1);
      float crackle=Mathf.Abs(white)>.97f?white*.35f:0f;
      s=lp1*1.1f+Mathf.Sin(2f*Mathf.PI*48f*t)*.14f+crackle;
      break;
     case 4: // Stormveil: high-altitude storm gale + low thunder bed
      lp1+=.055f*(white-lp1);lp2+=.01f*(white-lp2);
      s=lp1*.45f+lp2*.55f+Mathf.Sin(2f*Mathf.PI*62f*t)*.08f;
      break;
     default: // Astral: crystalline harmonic drone
      s=(Mathf.Sin(2f*Mathf.PI*220f*t)*.12f+Mathf.Sin(2f*Mathf.PI*330f*t)*.09f+Mathf.Sin(2f*Mathf.PI*495f*t)*(.06f+.04f*Mathf.Sin(2f*Mathf.PI*.25f*t)));
      break;
    }
    data[i]=Mathf.Clamp(s*fade,-.85f,.85f);
   }
   var clip=AudioClip.Create("Ambience_Realm_"+realm,len,1,sr,false);
   clip.SetData(data,0);ambientClips[realm]=clip;return clip;
  }

  static AudioClip EnsureFootstepClip(int idx){
   if(footstepClips[idx])return footstepClips[idx];
   const int sr=22050;float dur=.13f;int len=(int)(sr*dur);
   var data=new float[len];
   uint seed=(uint)(3571*(idx+3));float lp=0f;
   for(int i=0;i<len;i++){
    seed=seed*1664525u+1013904223u;
    float white=((seed>>8)&0xFFFF)/32768f-1f;
    float t=(float)i/sr;
    float env=Mathf.Exp(-t*(idx==2||idx==3?26f:34f))*Mathf.Clamp01(t/.004f);
    float s=0f;
    switch(idx){
     case 0: lp+=.22f*(white-lp);s=lp*.85f;break; // Grass: soft brush
     case 1: lp+=.08f*(white-lp);s=Mathf.Sin(2f*Mathf.PI*145f*Mathf.Exp(-t*18f)*t)*.5f+lp*.45f;break; // Stone: crisp tap
     case 2: lp+=.48f*(white-lp);s=lp*(.75f+.25f*Mathf.Sin(t*140f));break; // Sand: granular shuffle
     case 3: lp+=.32f*(white-lp);s=(lp+white*.22f)*.8f;break; // Snow: crisp crunch
     case 4: s=Mathf.Sin(2f*Mathf.PI*190f*Mathf.Exp(-t*14f)*t)*.65f+Mathf.Sin(2f*Mathf.PI*310f*t)*Mathf.Exp(-t*42f)*.25f;break; // Wood: hollow knock
     default: s=Mathf.Sin(2f*Mathf.PI*1480f*t)*Mathf.Exp(-t*28f)*.32f+Mathf.Sin(2f*Mathf.PI*2220f*t)*Mathf.Exp(-t*34f)*.24f+Mathf.Sin(2f*Mathf.PI*160f*t)*Mathf.Exp(-t*40f)*.35f;break; // Crystal: resonant chime
    }
    data[i]=Mathf.Clamp(s*env,-.9f,.9f);
   }
   var clip=AudioClip.Create("Footstep_"+(FootstepSurface)idx,len,1,sr,false);
   clip.SetData(data,0);footstepClips[idx]=clip;return clip;
  }
 }
}
