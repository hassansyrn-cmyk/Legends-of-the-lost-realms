using UnityEngine;
namespace LostRealms {
 public partial class Enemy:MonoBehaviour {
  public int Kind;public bool Boss;public float Health,MaxHealth,Radius;public string DisplayName;public CharacterVisual Visual;
   Vector3 center,target,attackOrigin;Vector2 area;float timer,burnUntil,freezeUntil,burnTick;int phase=1,attackCount;float bossAddAt;enum State{Patrol,Notice,Windup,Attack,Recover,Dead}State state;GameObject warning;float baseY;
   bool falling;Vector3 pushDir;float pushSpeed,pushRemaining;
   public void ShiftCenter(Vector3 delta){center+=delta;baseY+=delta.y;}
   // Attack Token system: at most MaxMeleeTokens melee enemies press the attack
   // at once; the rest hold a ring around the player and strafe instead of
   // dogpiling. Bosses and ranged kinds are exempt and always attack.
   public bool HoldsToken;static readonly System.Collections.Generic.List<Enemy> TokenHolders=new System.Collections.Generic.List<Enemy>();
   const int MaxMeleeTokens=2;
   static int FreeTokens{get{TokenHolders.RemoveAll(e=>!e||e.Health<=0);return EndgameSystem.MaxMeleeTokens(RealmGame.I?RealmGame.I.Save:null)-TokenHolders.Count;}}
   bool TryAcquireToken(){
    if(HoldsToken)return true;
    if(FreeTokens<=0)return false;
    TokenHolders.Add(this);HoldsToken=true;return true;
   }
   void ReleaseToken(){if(!HoldsToken)return;HoldsToken=false;TokenHolders.Remove(this);}
   Renderer[] skin;MaterialPropertyBlock bodyBlock;bool glowActive;float flashUntil;Color flashColor;
   static readonly System.Collections.Generic.Dictionary<Material,Material> emissiveShared=new System.Collections.Generic.Dictionary<Material,Material>();
   static readonly int EmissionColorId=Shader.PropertyToID("_EmissionColor");
   [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
   static void ResetEnemyStatics(){emissiveShared.Clear();TokenHolders.Clear();}
   static Material EmissiveShared(Material source){
    if(!source)return null;
    if(emissiveShared.TryGetValue(source,out var shared)&&shared)return shared;
    shared=new Material(source){name=source.name+" (EnemyEmissive)"};
    shared.EnableKeyword("_EMISSION");
    shared.SetColor(EmissionColorId,Color.black);
    emissiveShared[source]=shared;
    return shared;
   }
  // Per-kind tuning so each enemy family reads and plays differently:
  // goblins dart in, demons pressure, frost runners slip wide, the elemental
  // and caster are slower but hit harder / shoot from range.
    static readonly float[] NoticeRange={8.5f,10.5f,8.5f,9f,10.5f,8.5f,7f,13f,12f,12.5f,13f,11f,9f,12f,11f,10.5f,10f,12f,9f,10f,10.5f,12.5f,10f,12f,9f,10f,12f,14f,20f,14f,16f,22f};
    static readonly float[] ChaseSpeed={2.3f,2.05f,2.3f,2.5f,2.05f,2.3f,1.5f,1.15f,2.1f,2.3f,2.5f,2.9f,3.1f,1.2f,2.6f,2.2f,2.7f,2.4f,3.2f,2.1f,2.3f,2.3f,2.65f,2.35f,1.7f,1.65f,3f,1.9f,2.8f,3.1f,1.7f,3f};
    static readonly int[] MeleeDamage={1,2,1,1,2,1,2,1,2,2,2,1,2,1,3,2,2,2,1,2,3,3,1,2,3,2,2,2,3,2,2,3};
   // Each family's vulnerable element (0 ember, 1 frost, 2 gale). Matching the
   // player's current element deals bonus damage and triggers that reaction.
    static readonly int[] Weakness={2,1,0,0,1,0,2,2,0,1,0,2,0,1,0,1,0,1,1,0,2,2,0,1,1,1,1,0,2,2,0,1};
   public static int WeaknessOf(int kind)=>Weakness[Mathf.Clamp(kind,0,Codex.Kinds-1)];
   public int? OverrideWeakElement;
   public int WeakElement=>OverrideWeakElement??Weakness[Mathf.Clamp(Kind,0,Codex.Kinds-1)];
  // Winged families use the same grounded collision body as other enemies.
  // Elite affixes (non-boss, stage>=3): 1 Shielded, 2 Burning, 4 Swift, 8 Vampiric, 16 Armored.
  public int Affix;float shield;float speedMul=1f;float comboNext;int comboLeft;bool Ranged=>Kind==7||Kind==13||Kind==17;
   public int BossPhase=>phase;
   // True while a strike is telegraphed — drives the off-screen danger arrows.
   public bool Telegraphing=>state==State.Windup;public bool Striking=>state==State.Attack;
   internal bool HasMeleeWarning=>Telegraphing&&warning&&UsesMeleeStrike;
   internal bool UsesMeleeStrike=>!Boss&&!Ranged&&Kind!=1&&Kind!=12;
   // Notice beat (open world NoticeBeat): the spotter startles back and calls "!" so the player reads who saw them.
   public static int Startles{get;private set;}
   public static float ComputeMaxHealth(int kind,bool boss,int level,int realm){
    float hp;
    if(boss){
     if(kind==31)hp=340f;
     else if(kind==28)hp=285f;
     else if(kind==21)hp=245f;
     else if(kind==10)hp=195f;
     else if(kind==9)hp=145f;
     else if(kind==8)hp=95f;
     else hp=95f+realm*50f;
    }else{
     float b=level<=5?3.5f+level*.45f:level<=15?5.75f+(level-5)*1.15f:17.25f+(level-15)*1.95f;
     float mult=kind==14?2.5f:kind==24?1.9f:kind==23?1.35f:1f;
     hp=b*mult;
    }
    return hp*EndgameSystem.EnemyHealthMult(RealmGame.I?RealmGame.I.Save:null);
   }
   public void ApplyBossMechanicDamage(float amount){if(Health<=0f)return;ApplyDamage(Mathf.Max(0f,amount));}
   void Startle(){Startles++;var col=GetComponent<CapsuleCollider>();DamageTip.Show(transform.position+Vector3.up*((col?col.height:1.8f)+.35f),"!",new Color(1f,.55f,.2f));ShowAffixBanner();var f=Visual?Visual.GetComponent<EnemyFlinch>():null;if(f)f.Startle();}
  public void Configure(int kind,bool boss,Vector3 anchor,Vector2 island){Kind=kind;Boss=boss;center=anchor;area=island;baseY=transform.position.y;Radius=boss?1.1f:kind>=14?.7f:.5f;int lvl=RealmGame.I?RealmGame.I.Level:1,rlm=RealmGame.I?RealmGame.I.Realm:0;MaxHealth=ComputeMaxHealth(kind,boss,lvl,rlm);Health=MaxHealth;
   if(boss)bossAddAt=RealmGame.I.Elapsed+11f;
    string[] roles={"Goblin","Demon","Goblin","Frost","Demon","Goblin","Elemental","Caster","Heartwood","Sunscar","Whiteout","Flyer","Bomber","Summoner","Elite","Skeleton","BriarGoblin","EmberDemon","Spider","Footman","DogKnight","DogKnight","IronGoblin","AshDemon","StoneBrute","Sunscar","StormStalker","StormScribe","TempestRegent","AstralSentinel","StarOracle","FractureKeeper"};string role=roles[Mathf.Clamp(kind,0,Codex.Kinds-1)];DisplayName=boss?new[]{"HEARTWOOD COLOSSUS","LAVA GOLEM","WHITEOUT GUARDIAN","EMBERFALL WARDEN","TEMPEST REGENT","FRACTURE KEEPER"}[RealmGame.I.Realm]:role;
   if(boss&&kind==9)role="StoneBrute";
   if(boss&&RealmGame.I.Realm==3)role="LavaBoss";
   if(kind>=22&&kind<Codex.Kinds)DisplayName=Codex.Entries[kind].Name;
   Visual=CharacterVisual.Create(role,transform,boss?(kind==9?4.5f:3.6f):kind==30?2.1f:kind==29?1.9f:kind==27?2.25f:kind==26?1.8f:kind==25?2.1f:kind==24?2.4f:kind==23?1.95f:kind==22?1.5f:kind==6?2.5f:kind==14?2.2f:kind==15?1.7f:kind==16?1.35f:kind==17?1.85f:kind==18?0.6f:kind==19?1.75f:kind==20?1.4f:1.65f,RealmGame.I.Accent);RealmGame.I.Enemies.Add(this);state=State.Patrol;timer=.5f;target=center;
   if(IsLavaBoss)LavaBossWeapon.Attach(Visual);
   ExpansionEnemyAccessories.Attach(Visual,kind);
    skin=Visual?Visual.GetComponentsInChildren<Renderer>(true):null;
    if(skin!=null&&skin.Length>0){
     var shared=EmissiveShared(skin[0].sharedMaterial);
     if(shared)skin[0].sharedMaterial=shared;
     bodyBlock=new MaterialPropertyBlock();
    }
    gameObject.AddComponent<EnemyAura>().Setup(Weakness[Mathf.Clamp(kind,0,Codex.Kinds-1)],boss);
    ContactShadow.Attach(gameObject,boss?2.6f:1.05f);
    if(!boss&&gameObject.name!="Training Golem"&&RealmGame.I!=null&&RealmGame.I.Level>=3){
     float chance=Mathf.Clamp01((RealmGame.I.Level-2)*.06f);
     if(Random.value<chance){
      int pick=Random.Range(0,5);Affix=pick==0?1:pick==1?2:pick==2?4:pick==3?8:16;
      if(Random.value<EndgameSystem.DualAffixChance(RealmGame.I.Save,RealmGame.I.Level)){int p2=(pick+Random.Range(1,5))%5;Affix|=p2==0?1:p2==1?2:p2==2?4:p2==3?8:16;}
      if((Affix&1)!=0)shield=MaxHealth*.35f;
      if((Affix&4)!=0)speedMul=1.28f;
      Color ac=Affix==1?new Color(.4f,.9f,1f):Affix==2?new Color(1,.5f,.15f):Affix==4?new Color(1,.9f,.3f):Affix==8?new Color(.75f,.4f,1f):new Color(.9f,.9f,.95f);
      Art.Ring(new Vector3(0,.06f,0),Radius+.55f,ac,transform);
     }
    }
    // Restyled families (Goblin/Demon/Frost/Elemental/Caster + the bosses) are
    // static showcase meshes too — everything without a real Animator and
    // without the primitive fallback (which bobs itself) gets the idle motion.
    if(Visual&&!Visual.animator&&!Visual.UsesFallback)gameObject.AddComponent<EnemyIdleMotion>().Setup(0f);
    if(Visual&&!Visual.UsesFallback)Visual.gameObject.AddComponent<EnemyFlinch>();
     if(Visual&&Visual.animator&&(kind>=15&&kind<=18))Visual.animator.enabled=false;
     if(kind==15&&Visual)gameObject.AddComponent<SkeletonLimbMotion>().Setup(Visual);
     if(kind==16&&Visual)gameObject.AddComponent<SkeletonLimbMotion>().Setup(Visual,"upper_arm.L","upper_arm.R",null,null,null,null);
     if(kind==17&&Visual)gameObject.AddComponent<SkeletonLimbMotion>().Setup(Visual,"upper_arm.L","upper_arm.R","wing_upper.L","wing_lower.L","wing_upper.R","wing_lower.R");
     if(kind==18&&Visual)gameObject.AddComponent<SpiderLimbMotion>().Setup(Visual);
    // Block Aster: a real (non-trigger) capsule so the CharacterController
    // cannot walk through the enemy. Damage stays manual (no contact damage).
    BuildBody(boss?(kind==9?4.5f:3.6f):kind==30?2.1f:kind==29?1.9f:kind==27?2.25f:kind==26?1.8f:kind==25?2.1f:kind==24?2.4f:kind==23?1.95f:kind==22?1.5f:kind==6?2.5f:kind==14?2.2f:kind==15?1.7f:kind==16?1.35f:kind==17?1.85f:kind==18?.9f:kind==19?1.75f:kind==20?1.4f:1.65f,boss?(kind==9?1.35f:1.15f):kind==18?.4f:kind>=14?.55f:.5f);
    InitPoise();

   }
   void Update(){var game=RealmGame.I;if(game.Screen!=GameScreen.Playing)return;float dt=Time.deltaTime;
   desiredMotion=Vector3.zero;
   if(state==State.Dead||game.HeartwoodIsWaiting(this))return;
   TickCombatV2(dt);
   if(falling){CancelNamedSignature();return;}
   TickBomberKnockbackCollision();
   TickWingedHover();
   if(!(Kind==31&&AstralWard)&&RealmGame.I.Elapsed<burnUntil&&RealmGame.I.Elapsed>=burnTick){burnTick=RealmGame.I.Elapsed+(BuildProgression.Has(RealmGame.I.Save,12)?.45f:.7f);ApplyDamage(.5f);if(Health<=0)return;}
   if(RealmGame.I.Elapsed<freezeUntil){if(Boss||!PoiseSystem)Visual.Play("idle");return;} // V2: non-bosses freeze solid mid-pose
   if(glowActive&&RealmGame.I.Elapsed>=flashUntil)ClearGlow();
   if(Boss){int next=Health<MaxHealth*.33f?3:Health<MaxHealth*.67f?2:1;if(next>phase){phase=next;game.Tell(DisplayName+" / PHASE "+phase);Vfx.Play("ga_vfx_Shockwave_01",transform.position+Vector3.up*1.5f,Quaternion.identity,1.7f);game.Sound("boss_roar_"+Kind,RealmAudio.BossPitch(Kind));}}
    if(Boss&&Kind!=28&&Kind!=31&&phase>=2&&RealmGame.I.Elapsed>=bossAddAt){bossAddAt=RealmGame.I.Elapsed+(15f-RealmGame.I.Realm*2f);SummonHeralds();}
   // Pose override (victory/gethit/dizzy): the AI pauses while the pose plays,
   // but phase escalation and summons above still progress.
   if(poseUntil>RealmGame.I.Elapsed){Visual.Play(poseState);return;}
   if(Kind==31){UpdateFractureKeeper(dt);return;}
   if(Kind==30){UpdateStarOracle(dt);return;}
   if(Kind==28){UpdateStormGuardian(dt);return;}
   if(Kind==27){UpdateStormScribe(dt);return;}
   if(IsWhiteoutBoss){UpdateWhiteoutBoss(dt);return;}
   if(IsDesertLavaGuardian){UpdateDesertGuardian(dt);return;}
   if(IsGolemBoss){UpdateGolemBoss(dt);return;}
   if(IsLavaBoss){UpdateLavaBoss(dt);return;}
   if(UpdateNamedSignature(dt))return;
   timer-=dt;Vector3 delta=game.Player.transform.position-transform.position;delta.y=0;float distance=delta.magnitude;bool sameHeight=Mathf.Abs(game.Player.transform.position.y-baseY)<3;
   switch(state){
    case State.Patrol:
     Visual.Play("walk");if(timer<=0){float x=Mathf.Sin(RealmGame.I.Elapsed*.7f)*area.x*.24f,z=Mathf.Cos(RealmGame.I.Elapsed*.5f)*area.y*.22f;target=center+new Vector3(x,.03f,z);timer=2;}
      MoveTo(target,.7f,dt);if(distance<(Boss?17:NoticeRange[Mathf.Clamp(Kind,0,Codex.Kinds-1)])&&sameHeight){state=State.Notice;timer=.4f;bomberTick1=bomberTick2=false;game.Sound(Boss?("boss_roar_"+Kind):"enemy_warning"+VoiceFamily(Kind),Boss?RealmAudio.BossPitch(Kind):1f);if(!Boss)Startle();
       // Aggro sharing: nearby patrolling kin join the fight.
       foreach(var other in game.Enemies){if(!other||other==this||other.Boss||other.Health<=0)continue;if(other.state==State.Patrol&&Vector3.Distance(other.transform.position,transform.position)<8f){other.state=State.Notice;other.timer=.55f;}}}break;
    case State.Notice:
      Face(game.Player.transform.position,dt);
      float chase=(Boss?1.8f+RealmGame.I.Realm*.15f+phase*.2f:ChaseSpeed[Mathf.Clamp(Kind,0,Codex.Kinds-1)]*speedMul)*EndgameSystem.EnemySpeedMult(game.Save,Boss);
      // Token gate: only token-holding melee enemies close in and swing.
      bool tokened=Boss||Ranged||TryAcquireToken();
      bool advancing=Ranged?(distance<3.4f||distance>3.6f):!tokened||distance>(Boss?4:2.1f);
      Visual.Play(advancing?(chase>2.25f?"run":"walk"):"idle");
      if(advancing)Visual.SetCurrentSpeed(Mathf.Clamp(chase/2.4f,.7f,1.25f));
      if(Ranged){
       // Ranged families keep their distance instead of closing in.
       if(distance<3.4f){Vector3 away=transform.position-game.Player.transform.position;away.y=0;if(away.sqrMagnitude<.01f)away=-transform.forward;MoveBodyTo(Clamp(transform.position+away.normalized*2f),chase,dt);}
       else if(distance>3.6f)MoveTo(game.Player.transform.position,chase,dt);
      }else if(TryBulwarkScreenGoal(game.Player.transform.position,out Vector3 screenGoal)){
       MoveTo(screenGoal,chase*.92f,dt);
      }else if(TryFlankGoal(game.Player,out Vector3 flankGoal,out float flankMult)){
       MoveTo(flankGoal,chase*flankMult,dt);
      }else if(!tokened){
       // No token: hold a ~3.1m ring around the player and strafe tangentially
       // so the squad circles and flanks instead of dogpiling.
       Vector3 toE=transform.position-game.Player.transform.position;toE.y=0;
       if(toE.sqrMagnitude<.01f)toE=-transform.forward;
       Vector3 tangent=Vector3.Cross(-(toE.normalized),Vector3.up)*(Kind%2==0?1:-1);
       MoveTo(Clamp(game.Player.transform.position+toE.normalized*3.1f+tangent*1.2f),chase*.8f,dt);
      }else if(distance>(Boss?4:2.1f))MoveTo(game.Player.transform.position,chase,dt);
      bool sameH=Mathf.Abs(transform.position.y-game.Player.transform.position.y)<2.5f;
      float maxAtkDist=Boss?6.0f:(Kind==7||Kind==13)?6.0f:2.4f;
      if(tokened&&timer<=0&&sameH&&distance<maxAtkDist){float realmTelegraph=Kind==12?.85f:Mathf.Max(0.50f,0.72f-game.Realm*0.06f);state=State.Windup;timer=(Boss?(1.05f-.1f*phase-game.Realm*0.04f):(Kind==13?Mathf.Max(0.65f,0.90f-game.Realm*0.07f):realmTelegraph))*EndgameSystem.EnemyTelegraphMult(game.Save,Boss);bomberTick1=bomberTick2=false;target=game.Player.transform.position;target.y=baseY;attackOrigin=transform.position;attackCount++;
      Vector3 hitCenter=Boss?target:transform.position+transform.forward*1.2f;float hitRadius=Boss?2.2f+.3f*phase:1.15f;
      if(Vector3.Distance(hitCenter,game.Player.transform.position)<=hitRadius+0.8f) warning=CombatTelegraph.Create(hitCenter,hitRadius,timer,game.SceneRoot);
      Visual.PlayTimed("attack",timer+(Boss?.45f:.25f));}
     if(distance>22){ReleaseToken();state=State.Patrol;timer=0;}break;
    case State.Windup:
     if(!Boss&&distance<4.2f&&game.Level<=3&&!game.UsesVerdantDefenseCue(this))game.TriggerTip(1,"Enemy strike incoming! Press L / PARRY to deflect & stun!",4.5f);
     TickBomberWindup();
     Visual.Play("attack");Glow(new Color(1,.2f,.13f),.51f);if(timer<=0){ClearGlow();if(warning)Destroy(warning);state=State.Attack;timer=Boss?.45f:.25f;CommitAttack();}break;
    case State.Attack:
     if(timer<=0){ReleaseToken();state=State.Recover;timer=Boss?1.65f-.18f*phase:Kind==13?2.4f:1.1f;}break;
     case State.Recover:
      Visual.Play("idle");if(timer<=0){state=State.Notice;timer=.15f;}break;
   }
   // Elite (kind 14) telegraphed follow-up strikes.
   if(comboLeft>0&&RealmGame.I.Elapsed>=comboNext){
    comboLeft--;comboNext=RealmGame.I.Elapsed+.34f;
    int dmg=MeleeDamage[Mathf.Clamp(Kind,0,Codex.Kinds-1)];Vector3 dc=game.Player.transform.position-transform.position;
    if(dc.magnitude<3f&&Vector3.Dot(transform.forward,dc.normalized)>.0f){if(game.Player.Damage(dmg,transform.position))DamageTip.Show(game.Player.transform.position+Vector3.up*1.7f,"-"+dmg,new Color(1,.3f,.24f));}
    Visual.Restart("attack");
   }
  }
  void CommitAttack(){var g=RealmGame.I;g.Sound(Boss?"boss":"enemy_dash");
   if(Boss){int attack=(attackCount+Kind)%3;
    if(attack==0){StrikeZone.Create(target,2.2f+phase*.3f,2,.05f);if(phase>=2)StrikeZone.Create(target+Vector3.right*3.5f,1.5f,1,.8f);if(phase==3)StrikeZone.Create(target-Vector3.right*3.5f,1.5f,1,1.2f);}
    else if(attack==1){if(phase==3){RealmGame.I.Tell(RealmGame.I.Realm==0?"THORN WHEEL":RealmGame.I.Realm==1?"CINDER NOVA":RealmGame.I.Realm==2?"TEMPEST BURST":"EMBERFALL FLOOD",1.5f);int bolts=10+RealmGame.I.Realm;for(int i=0;i<bolts;i++){float angle=i*360f/bolts;EnemyBolt.Create(transform.position+Vector3.up*1.5f,Quaternion.Euler(0,angle,0)*Vector3.forward,6f,2,true);}}else{for(int i=0;i<phase+1;i++){float angle=(i-phase*.5f)*13;Vector3 dir=Quaternion.Euler(0,angle,0)*(target-transform.position).normalized;EnemyBolt.Create(transform.position+Vector3.up*1.2f,dir,5.5f,2,true);}}}
    else{Vector3 direction=(target-transform.position).normalized;Vector3 destination=Clamp(transform.position+direction*5);StrikeZone.Create(destination,2,2,.25f);MoveBodyTo(destination,20f,Time.deltaTime);}
   }
   else if(Kind==12){BomberDetonate(false);ApplyDamage(Health);}
   else if(Kind==13){int alive=0;foreach(var e in g.Enemies)if(e&&!e.Boss&&e.Health>0)alive++;if(alive<16){var minion=new GameObject("Summoned minion");minion.transform.SetParent(transform.parent);minion.transform.position=transform.position+transform.forward*1.6f;minion.AddComponent<Enemy>().Configure(RealmGame.I.Level>=7?16:0,false,center,area);Vfx.Play("ga_vfx_Implosion_01",transform.position+Vector3.up*.8f,Quaternion.identity,.9f);}}
   else if(Kind==17){
    Vector3 toP=(g.Player.transform.position+Vector3.up*.8f-transform.position-Vector3.up*1.1f).normalized;
    if(attackCount%3==0){for(int s=-1;s<=1;s++)EnemyBolt.Create(transform.position+Vector3.up*1.25f,Quaternion.Euler(0,s*12f,0)*toP,6.8f,2,false,17);}
    else EnemyBolt.Create(transform.position+Vector3.up*1.1f,toP,6.5f,2,false,17);
   }
    else if(Kind==7||Kind==1)EnemyBolt.Create(transform.position+Vector3.up*.9f,(g.Player.transform.position+Vector3.up*.8f-transform.position-Vector3.up*.9f).normalized,6,1);
   else{int dmg=MeleeDamage[Mathf.Clamp(Kind,0,Codex.Kinds-1)];if((Affix&2)!=0)dmg+=1;Vector3 d=g.Player.transform.position-transform.position;if(d.magnitude<3&&Vector3.Dot(transform.forward,d.normalized)>.05f){if(g.Player.Damage(dmg,transform.position)){DamageTip.Show(g.Player.transform.position+Vector3.up*1.7f,"-"+dmg,new Color(1,.3f,.24f));if((Affix&8)!=0){Health=Mathf.Min(MaxHealth,Health+.8f);}}}if(Kind==14){comboLeft=2;comboNext=RealmGame.I.Elapsed+.34f;}}
   }
   // Phase-2 boss mechanic: each realm guardian calls its own minions into the
   // arena every ~15s (capped so the fight never becomes an add-spam). Realm
   // theming: Verdant summons briar goblins, Burning summons ember demons, the
   // Frozen guardian summons frost demons.
   void SummonHeralds(){
    int alive=0;foreach(var e in RealmGame.I.Enemies)if(e&&!e.Boss&&e.Health>0&&Vector3.Distance(e.transform.position,transform.position)<16f)alive++;
    if(alive>=4){bossAddAt=RealmGame.I.Elapsed+3f;return;}
    int addKind=RealmGame.I.Realm==0?16:RealmGame.I.Realm==1?17:RealmGame.I.Realm==2?3:18;
    var add=new GameObject("Herald of "+DisplayName);
    add.transform.SetParent(transform.parent);
    // Spawn directly beside the warden: the arena Clamp() rebuilds the point
    // from center/area and has been teleporting heralds far off the arena.
    Vector3 spawnPos=transform.position+(Quaternion.Euler(0,Random.Range(0,360),0)*Vector3.forward*2.2f);
    spawnPos.y=transform.position.y+.15f;
    add.transform.position=spawnPos;
    add.AddComponent<Enemy>().Configure(addKind,false,center,area);
    Vfx.Play("ga_vfx_Implosion_01",add.transform.position+Vector3.up*.9f,Quaternion.identity,1f);
    Vfx.Play("ga_vfx_Portal_02",add.transform.position+Vector3.up*1.2f,Quaternion.identity,1f);
    add.AddComponent<HeraldLeash>().Setup(this);
    RealmGame.I.Tell(RealmGame.I.Realm==0?"The colossus calls its children…":RealmGame.I.Realm==1?"The titan's flame kindles…":RealmGame.I.Realm==2?"The guardian stirs the tempest…":"The warden's embers breathe…",2.5f);
   }
   void Face(Vector3 p,float dt){Vector3 d=p-transform.position;d.y=0;if(d.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(d),dt*8);}
    void MoveTo(Vector3 p,float speed,float dt){
     if(falling)return;
     Face(p,dt);Vector3 goal=Clamp(p);var player=RealmGame.I.Player;
     if(!Boss&&player){Vector3 axis=player.transform.position-transform.position;axis.y=0;if(axis.sqrMagnitude>.01f){Vector3 perp=Vector3.Cross(axis.normalized,Vector3.up);goal+=perp*Mathf.Sin(Kind*2.3f+RealmGame.I.Elapsed*.5f)*.85f;}}
     if(player){Vector3 d=goal-player.transform.position;d.y=0;float minDist=Mathf.Max(Radius,.5f)+.34f;if(d.sqrMagnitude<minDist*minDist){d=d.sqrMagnitude>.0001f?d.normalized*minDist:Vector3.right*minDist;goal=player.transform.position+d;goal.y=baseY;goal=Clamp(goal);}}
     MoveBodyTo(goal,speed,dt);
    }
   Vector3 Clamp(Vector3 p)=>new Vector3(Mathf.Clamp(p.x,center.x-area.x*.5f+Radius+.2f,center.x+area.x*.5f-Radius-.2f),baseY,Mathf.Clamp(p.z,center.z-area.y*.5f+Radius+.2f,center.z+area.y*.5f-Radius-.2f));
   public void PushBack(Vector3 dir,float distance,float duration=0.2f){
    if(Boss)distance*=.45f;
    dir.y=0;pushDir=dir.sqrMagnitude>.001f?dir.normalized:transform.forward;
    float currentDist=pushRemaining*pushSpeed;
    float totalDist=Mathf.Max(currentDist,distance);
    float totalDur=Mathf.Max(pushRemaining,duration);
    pushSpeed=totalDist/Mathf.Max(0.05f,totalDur);
    pushRemaining=totalDur;
   }
   public void Stun(float seconds){
    if(Health<=0)return;
    if(IsLavaBoss){lavaRoaring=false;Visual.transform.localPosition=Vector3.zero;poseState="dizzy";poseUntil=RealmGame.I.Elapsed+.9f;}
    CancelNamedSignature();ReleaseToken();state=State.Recover;timer=Mathf.Max(timer,seconds);comboLeft=0;ClearGlow();
    if(warning){Destroy(warning);warning=null;}
    Visual.Play("idle");
   }
   public void IgniteRelic(){if(Health<=0||(Kind==31&&AstralWard))return;burnUntil=RealmGame.I.Elapsed+3f;burnTick=RealmGame.I.Elapsed+.7f;}
   public void Hit(float damage,int power,bool elemental,Vector3 knockDir=default,bool guardBreak=false){
    if(Health<=0||!gameObject.activeInHierarchy||(RealmGame.I&&RealmGame.I.HeartwoodIsWaiting(this)))return;
    if(Kind==31&&AstralWard){DamageTip.Show(transform.position+Vector3.up*2,"WARD — MATCH THE FOCUS",new Color(.7f,.5f,1));return;}
    RealmGame.I?.ComboHit();
    bool wasBurning=Burning,wasFrozen=Frozen,trueElemental=elemental; // statuses before this blow (elemental reactions)
    bool weak=power>=0&&power<3&&WeakElement==power;
    if(weak)elemental=true;
    lastHitElement=elemental&&power>=0&&power<3?power:-1;
    // guardBreak: heavy weapons (greataxes/hammers) smash through the kind-5
    // front block instead of being shrugged off.
    if((Kind==5||DungeonShield)&&!elemental&&!guardBreak&&state!=State.Recover&&Vector3.Dot(transform.forward,(RealmGame.I.Player.transform.position-transform.position).normalized)>.5f){
     RealmGame.I.Tell("Shielded! Strike from behind or use a power.",1);
     HitSpark.Burst(transform.position+Vector3.up*.9f,-transform.forward,new Color(.9f,.9f,1f),8);
     return;
    }
     if(elemental){
      if(power==0){burnUntil=RealmGame.I.Elapsed+3;burnTick=RealmGame.I.Elapsed+(BuildProgression.Has(RealmGame.I.Save,12)?.45f:.7f);}
      if(power==1){
       CancelNamedSignature();
       float fDur=Boss?.6f:2.2f;
       if(BuildProgression.Has(RealmGame.I.Save,13))fDur*=1.25f;
       if(BuildProgression.HasSet2(RealmGame.I.Save,1))fDur+=.8f;
       freezeUntil=RealmGame.I.Elapsed+fDur;
       if(IsLavaBoss)Stun(.6f);
       if(warning){var countdown=warning.GetComponent<CombatTelegraph>();if(countdown)countdown.HoldUntil(freezeUntil);}
      }
      if(power==2){
       Vector3 away=(transform.position-RealmGame.I.Player.transform.position).normalized;
       // V2 gale: an updraft that lifts light foes into a juggle instead of a long shove toward the edge.
       if(PoiseSystem&&!Boss&&trueElemental&&Controller&&Controller.enabled)Launch(away,6.2f,1.1f);
       else PushBack(away,Boss?1f:2.8f,0.22f);
       Vfx.Play("ga_vfx_Implosion_01",transform.position+Vector3.up*.8f,Quaternion.identity,.8f);
      }
     }
     // Physical knockback impulse (smooth pushback so enemies don't teleport or disappear)
     Vector3 k=knockDir==default?(transform.position-RealmGame.I.Player.transform.position).normalized:knockDir.normalized;
     PushBack(k,Boss?.4f:1.2f,.18f);

    float real=damage*(Boss&&state==State.Recover?1.35f:1)*(weak?1.5f:1);
    if(Boss&&BossArenaMechanics.HasActiveRootTether(this))real*=.68f;
    if(elemental)ElementalReaction(power,wasBurning,wasFrozen,ref real);
    if(wasFrozen&&freezeUntil>RealmGame.I.Elapsed&&(power==1||damage>=2.4f)){
     freezeUntil=0;
     float shatterMult=1.5f*(BuildProgression.Has(RealmGame.I.Save,9)?1.12f:1f)*(BuildProgression.HasSet2(RealmGame.I.Save,1)?1.25f:1f);
     real*=shatterMult;
     Vfx.Play("ga_vfx_Impact_01",transform.position+Vector3.up*(Boss?1.8f:.9f),Quaternion.identity,1.2f);KenneyPuff.Burst(transform.position+Vector3.up*(Boss?1.8f:.9f),new Color(.7f,.92f,1f),14,1f); // ga_vfx_Nova_01 is not in the project
     DamageTip.Show(transform.position+Vector3.up*(Boss?2.5f:1.5f),"ICE SHATTER!",new Color(.35f,.92f,1f));
     RealmGame.I.Sound("impact");
    }
    if((Affix&16)!=0)real*=.75f;
   if(shield>0f){float absorbed=Mathf.Min(shield,real*(guardBreak?2f:1f));shield-=absorbed;real=Mathf.Max(0,real-absorbed);if(shield<=0f){Vfx.Play("ga_vfx_Implosion_01",transform.position+Vector3.up*1f,Quaternion.identity,.8f);RealmGame.I.Tell("Guard broken!",1);}}
   if(real>0&&weak&&RealmGame.I.Trial)RealmGame.I.Trial.WeaknessHit();
   ApplyDamage(real);
   if(Kind>=22&&Kind<Codex.Kinds&&Health>0&&real>0&&state!=State.Windup&&state!=State.Attack){
    poseState=Kind==25||Kind>=26?"gethit":"hit";poseUntil=RealmGame.I.Elapsed+.2f;Visual.PlayTimed(poseState,.2f);
   }
   // Heavy hits interrupt boss attacks: a stagger window rewards charged
   // timing and ripostes (pose plays via the pose gate).
   if(Boss&&real>=4.5f&&(state==State.Windup||state==State.Attack)&&Health>0){
    poseState="gethit";poseUntil=RealmGame.I.Elapsed+.45f;
    state=State.Recover;timer=.6f;ClearGlow();if(warning){Destroy(warning);warning=null;}
   }
   RealmGame.I.Sound("impact");if(Kind==15&&Health>0)RealmGame.I.Sound("enemy_hurt_skeleton");
   RealmGame.I.CameraRig.Shake=Boss?.22f:.12f;

   Color hitCol=power==0?new Color(1f,.45f,.1f):power==1?new Color(.2f,.85f,1f):new Color(.2f,1f,.55f);
   Vfx.Play(elemental?"ga_vfx_Explosion_01":"ga_vfx_Impact_01",transform.position+Vector3.up*(Boss?1.7f:.9f),Quaternion.identity,Boss?1.15f:.6f);
   if(weak){DamageTip.Show(transform.position+Vector3.up*(Boss?2.35f:1.3f),"WEAK  "+Mathf.Max(1,Mathf.RoundToInt(real)),hitCol);Vfx.Play("ga_vfx_Electricity_01",transform.position+Vector3.up*1.2f,Quaternion.identity,.8f);}
   else DamageTip.Show(transform.position+Vector3.up*(Boss?2.2f:1.15f),"-"+Mathf.Max(1,Mathf.RoundToInt(real)),hitCol);
   // Directional flinch: the body leans away from the blow, sized by the hit
   // weight (light twist → heavy stagger → finisher knockback lean).
   if(Visual&&!Visual.UsesFallback){var flinch=Visual.GetComponent<EnemyFlinch>();if(flinch)flinch.Hit(k,real,Boss);}
   CombatFeel.OnEnemyHit(this,real,weak,guardBreak,k);
  }
  void Glow(Color color,float duration){
   flashColor=color;flashUntil=RealmGame.I.Elapsed+duration;glowActive=true;
   if(skin!=null&&skin.Length>0&&skin[0]&&bodyBlock!=null){
    skin[0].GetPropertyBlock(bodyBlock);
    bodyBlock.SetColor(EmissionColorId,color*1.6f);
    skin[0].SetPropertyBlock(bodyBlock);
   }
  }
  void ClearGlow(){
   if(!glowActive)return;glowActive=false;
   if(skin!=null&&skin.Length>0&&skin[0]&&bodyBlock!=null){
    skin[0].GetPropertyBlock(bodyBlock);
    bodyBlock.SetColor(EmissionColorId,Color.black);
    skin[0].SetPropertyBlock(bodyBlock);
   }
  }
  void ApplyDamage(float amount){
   Health=Mathf.Max(0,Health-amount);
   if(Health<=0){
    CancelNamedSignature();state=State.Dead;comboLeft=0;ReleaseToken();if(IsLavaBoss)Visual.transform.localPosition=Vector3.zero;if(RealmGame.I.Trial)RealmGame.I.Trial.EnemyDefeated();ClearGlow();if(warning)Destroy(warning);Visual.Restart("death");
     var collider=GetComponent<Collider>();if(collider)collider.enabled=false;
     RealmGame.I.Coins+=Mathf.RoundToInt((Boss?20:3)*CombatStyle.GoldBonusMultiplier);RealmGame.I.Kills++;RealmGame.I.Sound(Boss?"enemy_defeat":DefeatVoice(Kind));
     if(RealmGame.I.Save!=null){
      if(Boss){
       RealmGame.I.Save.realmShards+=6;
       RealmGame.I.Save.sovereignEssence+=10;
       int trophyIdx=Mathf.Clamp(RealmGame.I.Realm,0,ChestSystem.BossTrophyWeapons.Length-1);
       ChestSystem.GrantCuratedWeapon(RealmGame.I,ChestSystem.BossTrophyWeapons[trophyIdx],"Guardian Trophy");
       BuildProgression.OnBossDefeated(RealmGame.I,Kind,RealmGame.I.Realm);
      }else if(Kind==14||Affix!=0){
       RealmGame.I.Save.realmShards+=Kind==14?2:1;
      }
     }
     CombatFeel.OnEnemyKilled(this);
     FracturedRift.OnEnemyKilled(RealmGame.I.Player);
     if(RealmGame.I.Player)RealmGame.I.Player.AddBurst(Boss?30f:6f);
     if(Visual)Visual.Freeze=false;
     CombatVfx.OnKill(this);
    if(RealmGame.I.Elapsed<burnUntil){
     Vfx.Play("ga_vfx_Explosion_01",transform.position+Vector3.up*(Boss?1.8f:.9f),Quaternion.identity,1.15f);
     DamageTip.Show(transform.position+Vector3.up*1.6f,"CONFLAGRATION!",new Color(1f,.55f,.15f));
     var burnFoes=RealmGame.I.RentEnemySnapshot();
     try{for(int bi=0;bi<burnFoes.Count;bi++){
      var foe=burnFoes[bi];
      if(foe&&foe!=this&&foe.Health>0&&Vector3.Distance(transform.position,foe.transform.position)<4.2f){
       foe.Hit(2.5f,0,true,(foe.transform.position-transform.position).normalized);
      }
     }}finally{RealmGame.I.ReturnEnemySnapshot(burnFoes);}
     for(int i=BreakableCrate.All.Count-1;i>=0;i--){
      var c=BreakableCrate.All[i];if(!c)continue;
      if(Vector3.Distance(transform.position,c.transform.position)<4.5f)c.Break();
     }
    }
    // Loot gems: bosses shower, the Elite mini-boss pays well, affixed elites
    // drop a couple, regular enemies rarely drop one so gems become a real
    // stream that funds the Sanctuary's gem-only tracks.
    int loot=Boss?6:(Kind==14?4:(Affix!=0?2:(Random.value<.28f?1:0)));
    if(loot>0)RealmPickup.Drop(transform.position+Vector3.up*.5f,loot);
    AshPuff.Burst(transform.position+Vector3.up*(Boss?1.8f:.9f),new Color(.36f,.3f,.27f),Boss?26:14,Boss?1.6f:1f,Boss);
    ImpactMarks.Place(transform.position,.9f,Boss?new Color(.4f,.32f,.32f):new Color(.34f,.29f,.26f));
    if(Boss)Vfx.Play("ga_vfx_Explosion_01",transform.position+Vector3.up*1.4f,Quaternion.identity,1.7f);if(Boss)Vfx.Play("ga_vfx_MeteorRain_01",transform.position+Vector3.up*2f,Quaternion.identity,1.2f);
    if(Boss)RealmGame.I.Tell("Guardian restored. The realm gate is open.",5);
    float deathWait=IsLavaBoss?Mathf.Max(1.35f,Visual.ClipLength("death")):Boss?1.35f:1.05f;
    var fall=gameObject.AddComponent<EnemyDeathFall>();fall.Setup(deathWait);fall.Element=RealmGame.I.Elapsed<burnUntil?0:lastHitElement;fall.Undead=Kind==15;
    if(!IsLavaBoss)Destroy(gameObject,2.5f);
   }
  }
  void OnDisable(){CancelNamedSignature();ReleaseToken();if(Health>0&&(state==State.Windup||state==State.Attack)){if(warning)Destroy(warning);warning=null;state=State.Recover;timer=.8f;}}
  // Per-family voices from the open-world SFX batches (RealmAudio groups); bosses keep their roars.
  int lastHitElement=-1;
  static string VoiceFamily(int kind)=>kind==0||kind==2||kind==5||kind==16||kind==22?"_goblin":kind==15?"_skeleton":kind==4||kind==6||kind==14||kind==17||kind==23||kind==24||kind==25||kind==26?"_monster":"";
  static string DefeatVoice(int kind)=>kind==15?"enemy_defeat_skeleton":kind==0||kind==2||kind==5||kind==16||kind==22?"enemy_defeat_goblin":"enemy_defeat";
  void OnDestroy(){CancelNamedSignature();ReleaseToken();if(RealmGame.I)RealmGame.I.Enemies.Remove(this);}
 }
  public class EnemyBolt:MonoBehaviour {
   public static readonly System.Collections.Generic.List<EnemyBolt> Active=new System.Collections.Generic.List<EnemyBolt>();
   void OnEnable(){if(!Active.Contains(this))Active.Add(this);}
   void OnDisable(){Active.Remove(this);}
   Vector3 direction;float speed,life=5;int damage;Transform core,flare;Color tint;
   public bool Reflected{get;private set;}
   public void Deflect(Hero hero){
    if(Reflected)return;
    Reflected=true;
    var g=RealmGame.I;Enemy best=null;float bestDist=32f;
    if(g){foreach(var e in g.Enemies){if(!e||e.Health<=0||!e.gameObject.activeInHierarchy)continue;float d=Vector3.Distance(transform.position,e.transform.position);if(e.Boss&&d<34f){best=e;break;}if(d<bestDist){bestDist=d;best=e;}}}
    if(best){Vector3 to=(best.transform.position+Vector3.up*(best.Boss?1.5f:.9f)-transform.position);direction=to.sqrMagnitude>.001f?to.normalized:-direction;}
    else direction=hero?hero.transform.forward:-direction;
    speed=Mathf.Max(speed*1.6f,16f);life=3.5f;
    tint=new Color(.4f,.95f,1f);
    HitSpark.Burst(transform.position,-direction,Color.white,10);
   }
   static Mesh shardMesh,quadMesh;
   static readonly System.Collections.Generic.Dictionary<string,Material> boltMats=new System.Collections.Generic.Dictionary<string,Material>();
   [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
   static void ResetBoltStatics(){Active.Clear();boltMats.Clear();}
   static Mesh Shard(){
    if(shardMesh)return shardMesh;
    var m=new Mesh{name="Bolt shard"};
    m.vertices=new[]{new Vector3(0,.5f,0),new Vector3(0,-.5f,0),new Vector3(.22f,0,0),new Vector3(-.22f,0,0),new Vector3(0,0,.22f),new Vector3(0,0,-.22f)};
    m.triangles=new[]{0,2,4, 0,4,3, 0,3,5, 0,5,2, 1,4,2, 1,3,4, 1,5,3, 1,2,5};
    m.RecalculateNormals();m.RecalculateBounds();shardMesh=m;return m;
   }
   static Mesh Quad(){
    if(quadMesh)return quadMesh;
    var m=new Mesh{name="Bolt quad"};
    m.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};
    m.triangles=new[]{0,1,2,0,2,3};m.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};
    m.RecalculateNormals();m.RecalculateBounds();quadMesh=m;return m;
   }
   static Material BoltGlow(Color c){
    string key=ColorUtility.ToHtmlStringRGB(c);
    if(boltMats.TryGetValue(key,out var m))return m;
    m=new Material(Shader.Find("Standard")){name="Bolt glow "+key};
    m.SetColor("_Color",c);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*1.8f);
    m.SetFloat("_Metallic",0f);m.SetFloat("_Glossiness",.4f);boltMats[key]=m;return m;
   }
   // kind selects the warhead: 17 = ember-demon fire shard, boss = large void
   // shard, anything else = the standard ember bolt. Missing sprite textures
   // degrade gracefully to a bare glowing shard.
   public static void Create(Vector3 p,Vector3 dir,float speed,int damage,bool boss=false,int kind=1){
    var g=RealmGame.I;if(!g||!g.SceneRoot)return;
    var go=new GameObject(boss?"Boss spell":"Enemy spell");go.transform.SetParent(g.SceneRoot,false);go.transform.position=p;
    Color color=kind==17?new Color(1,.14f,.28f):boss?new Color(.66f,.32f,1f):new Color(1,.38f,.12f);
    float s=(boss?1.7f:1f)*(kind==17?1.2f:1f);
    var bolt=go.AddComponent<EnemyBolt>();bolt.direction=dir;bolt.speed=speed;bolt.damage=damage;bolt.tint=color;
    var coreGo=new GameObject("Bolt core");coreGo.transform.SetParent(go.transform,false);
    coreGo.AddComponent<MeshFilter>().sharedMesh=Shard();
    var cr=coreGo.AddComponent<MeshRenderer>();cr.sharedMaterial=BoltGlow(color);cr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;cr.receiveShadows=false;
    coreGo.transform.localScale=Vector3.one*.34f*s;bolt.core=coreGo.transform;
    var flareTex=Resources.Load<Texture2D>("VFX/Textures/flare_01");
    if(flareTex){
     var fl=new GameObject("Bolt flare");fl.transform.SetParent(go.transform,false);
     fl.AddComponent<MeshFilter>().sharedMesh=Quad();
     var mr=fl.AddComponent<MeshRenderer>();mr.sharedMaterial=Vfx.TintedSprite(flareTex,color);
     mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;
     fl.transform.localScale=Vector3.one*.95f*s;bolt.flare=fl.transform;
    }
    var smoke=Resources.Load<Texture2D>("VFX/Textures/smoke_04");
    if(smoke){
     var tr=new GameObject("Bolt trail");tr.transform.SetParent(go.transform,false);
     var ps=tr.AddComponent<ParticleSystem>();
     var main=ps.main;main.playOnAwake=false;ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
     main.loop=false;main.duration=10;main.startLifetime=.45f;main.startSpeed=0f;main.startSize=.4f*s;main.maxParticles=24;main.startColor=color;main.simulationSpace=ParticleSystemSimulationSpace.World;
     var em=ps.emission;em.rateOverTime=28;
     var sh=ps.shape;sh.enabled=false;
     var pr=tr.GetComponent<ParticleSystemRenderer>();pr.sharedMaterial=Vfx.TintedSprite(smoke,color);
     ps.Play();
    }
   }
   void Update(){
    var g=RealmGame.I;if(g.Screen!=GameScreen.Playing)return;float step=speed*Time.deltaTime;
    if(core)core.Rotate(320*Time.deltaTime,410*Time.deltaTime,0);
    if(flare&&Camera.main)flare.rotation=Camera.main.transform.rotation;
    if(Reflected){
     var snap=g.RentEnemySnapshot();
     try{for(int ri=0;ri<snap.Count;ri++){
      var e=snap[ri];if(!e||e.Health<=0)continue;
      if(Vector3.Distance(transform.position,e.transform.position+Vector3.up*(e.Boss?1.4f:.85f))<e.Radius+.75f){
       float reflDmg=e.Boss?Mathf.Max(14f,e.MaxHealth*.12f):Mathf.Max(6f,damage*3.5f);
       e.Hit(reflDmg,e.Boss?-1:(g.Player?g.Player.Power:-1),false,direction,true);
       e.PoiseHit(e.Boss?9f:99f);
       if(e.Boss){e.Stun(1.4f);DamageTip.Show(e.transform.position+Vector3.up*2.7f,"VOLLEY REFLECTED!",new Color(1f,.92f,.35f));}
       BurstFX();Destroy(gameObject);return;
      }
     }}finally{g.ReturnEnemySnapshot(snap);}
     transform.position+=direction*step;life-=Time.deltaTime;
     if(life<=0)Destroy(gameObject);
     return;
    }
    if(Physics.Raycast(transform.position,direction,out var hit,step,~0,QueryTriggerInteraction.Ignore)){
      if(hit.collider.GetComponent<Hero>()){
       bool hitDealt=g.Player.Damage(damage,transform.position);
       if(Reflected)return;
       if(hitDealt)DamageTip.Show(g.Player.transform.position+Vector3.up*1.7f,"-"+damage,new Color(1,.3f,.2f));
      }
     BurstFX();Destroy(gameObject);return;
    }
    transform.position+=direction*step;life-=Time.deltaTime;
     if(Vector3.Distance(transform.position,g.Player.transform.position+Vector3.up*.8f)<.7f){
      bool hitDealt=g.Player.Damage(damage,transform.position);
      if(Reflected)return;
      if(hitDealt)DamageTip.Show(g.Player.transform.position+Vector3.up*1.7f,"-"+damage,new Color(1,.3f,.2f));
     BurstFX();Destroy(gameObject);
    }else if(life<=0)Destroy(gameObject);
   }
   void BurstFX(){
    Vfx.Play("ga_vfx_Impact_01",transform.position,Quaternion.identity,.55f);
    KenneyPuff.Burst(transform.position,tint,10,.8f);
   }
  }
  public class StrikeZone:MonoBehaviour {
   float radius,delay,age;int damage;GameObject ring;
   public static void Create(Vector3 p,float radius,int damage,float delay){
    var g=RealmGame.I;if(!g||!g.SceneRoot)return;
    var go=new GameObject("Telegraphed strike");go.transform.SetParent(g.SceneRoot);go.transform.position=p;
    var z=go.AddComponent<StrikeZone>();z.radius=radius;z.damage=damage;z.delay=delay;
    z.ring=CombatTelegraph.Create(p,radius,delay,go.transform);
   }
   void Update(){
    var g=RealmGame.I;if(g.Screen!=GameScreen.Playing)return;age+=Time.deltaTime;if(age<delay)return;
    Vector3 d=g.Player.transform.position-transform.position;
    if(new Vector2(d.x,d.z).magnitude<radius&&Mathf.Abs(d.y)<1.2f){if(g.Player.Damage(damage,transform.position))DamageTip.Show(g.Player.transform.position+Vector3.up*1.7f,"-"+damage,new Color(1,.3f,.2f));}
    KenneyPuff.Burst(transform.position+Vector3.up*.2f,new Color(.62f,.56f,.46f),10,1f);
    Destroy(gameObject);
   }
  }
  public class DamageTip:MonoBehaviour {
   float age,life=.85f;Color color;TextMesh mesh;
   public static void Show(Vector3 pos,string text,Color color){
    var g=RealmGame.I;if(!g||!g.SceneRoot)return;
    var go=new GameObject("DamageTip");go.transform.SetParent(g.SceneRoot,false);go.transform.position=pos;
    go.transform.localScale=Vector3.one*.06f;
    var tip=go.AddComponent<DamageTip>();tip.color=color;
    tip.mesh=go.AddComponent<TextMesh>();
    LocalizedWorldText.Set(tip.mesh,text);tip.mesh.anchor=TextAnchor.MiddleCenter;tip.mesh.alignment=TextAlignment.Center;tip.mesh.fontSize=24;
    tip.mesh.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    tip.mesh.color=color;
    var renderer=go.GetComponent<MeshRenderer>();
    if(renderer)renderer.sharedMaterial=Vfx.TintedSprite(null,color); // shared: was a leaked material per hit
   }
   void Update(){
    var g=RealmGame.I;if(g&&g.Screen!=GameScreen.Playing)return;
    age+=Time.deltaTime;transform.position+=Vector3.up*Time.deltaTime*1.15f;
    if(Camera.main)transform.rotation=Camera.main.transform.rotation;
    float a=Mathf.Clamp01(1f-age/life);
    if(mesh)mesh.color=new Color(color.r,color.g,color.b,a);
    if(age>=life)Destroy(gameObject);
   }
  }
 public class AshPuff:MonoBehaviour {
  // Perf: one shared material + a per-puff MaterialPropertyBlock for the fade (was a new
  // Material and Shader.Find per cube, ~14 per death).
  Vector3 velocity;float age,duration;Color tint;Renderer body;static Material shared;static MaterialPropertyBlock block;static readonly int ColorId=Shader.PropertyToID("_Color");
  public static void Burst(Vector3 pos,Color color,int count,float spread,bool boss){
   for(int i=0;i<count;i++){
    var go=GameObject.CreatePrimitive(PrimitiveType.Cube);var c=go.GetComponent<Collider>();if(c)Destroy(c);
    go.transform.position=pos;float s=boss?.09f:.055f;go.transform.localScale=new Vector3(s,s,s);go.transform.rotation=Random.rotation;
    var ash=go.AddComponent<AshPuff>();
    ash.velocity=(Vector3.up*Random.Range(.4f,1.5f)+Random.insideUnitSphere*spread).normalized*Random.Range(1.1f,3.2f);
    ash.duration=Random.Range(.6f,1.1f);
    if(!shared)shared=new Material(Shader.Find("Sprites/Default")){name="Ash puff (shared)"};block??=new MaterialPropertyBlock();
    var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=shared;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
    ash.body=renderer;ash.tint=color;block.SetColor(ColorId,color);renderer.SetPropertyBlock(block);
   }
  }
  void Update(){
   age+=Time.deltaTime;velocity+=Vector3.down*6.5f*Time.deltaTime;
   transform.position+=velocity*Time.deltaTime;transform.Rotate(140f*Time.deltaTime,90f*Time.deltaTime,0);
   if(body){var c=tint;c.a*=Mathf.Clamp01(1f-age/duration);block.SetColor(ColorId,c);body.SetPropertyBlock(block);}
   if(age>=duration)Destroy(gameObject);
  }
 }
 // Death: the dying animation plays (rigged enemies fall with their death
 // clip, static meshes tip over), then the body bursts to ashes and vanishes
 // in place. It never moves down through the platform.
 public class EnemyDeathFall:MonoBehaviour {
  public int Element=-1;public bool Undead;Renderer[] tinted;static MaterialPropertyBlock tintBlock;static readonly int ColorId=Shader.PropertyToID("_Color");
  float age,ashAt;bool ashed,tip;Transform visual;Quaternion rest;
  public void Setup(float wait){ashAt=wait;}
  void Start(){
   var e=GetComponent<Enemy>();
   if(e&&e.Visual){visual=e.Visual.transform;rest=visual.localRotation;tip=!e.Visual.animator;}
   if(!tip)ashAt+=.7f;
   var idle=GetComponent<EnemyIdleMotion>();if(idle)idle.enabled=false;
   // Elemental deaths (open-world DeathStyle): ember chars with small flames, frost freezes the pose solid,
   // gale throws a swirl. Tint uses a property block, so no material copies.
   if(e&&e.Visual&&Element>=0&&Element<=1)tinted=e.Visual.GetComponentsInChildren<Renderer>();
   if(Element==0)Vfx.Play("ga_vfx_Flames_01",transform.position+Vector3.up*.5f,Quaternion.identity,e&&e.Boss?1f:.55f,transform);
   if(Element==1&&e&&e.Visual&&e.Visual.animator)e.Visual.animator.speed=0f;
   if(Element==2)Vfx.Play("ga_vfx_Tornado_01",transform.position,Quaternion.identity,e&&e.Boss?.9f:.5f);
  }
  void Update(){
   var g=RealmGame.I;if(g&&g.Screen==GameScreen.Playing)age+=Time.deltaTime;
   if(!ashed){
    if(tip&&visual){float t=Mathf.Clamp01(age/.5f);visual.localRotation=rest*Quaternion.Euler(-80f*t*t,0f,0f);}
    if(tinted!=null){tintBlock??=new MaterialPropertyBlock();var c=Color.Lerp(Color.white,CombatVfx.DeathTint[Element],Mathf.Clamp01(age/.5f));foreach(var r in tinted)if(r){r.GetPropertyBlock(tintBlock);tintBlock.SetColor(ColorId,c);r.SetPropertyBlock(tintBlock);}}
    if(age>=ashAt){ashed=true;AshPuff.Burst(transform.position+Vector3.up*.7f,CombatVfx.AshColour(Element,Undead),34,1.5f,false);if(Element==1){Vfx.Play("ga_vfx_Impact_01",transform.position+Vector3.up*.8f,Quaternion.identity,1.1f);KenneyPuff.Burst(transform.position+Vector3.up*.8f,new Color(.7f,.92f,1f),16,1.1f);}foreach(var r in GetComponentsInChildren<Renderer>(true))r.enabled=false;}
   }else if(age>=ashAt+1f)Destroy(gameObject);
  }
 }
 // Three orbiting motes tinted to the family's weakness element: a readable,
 // cheap in-world cue that matches the HUD health-bar color.
 public class EnemyAura:MonoBehaviour {
  int element;float radius;Transform[] motes;Material mat;
  public void Setup(int elem,bool boss){
   element=Mathf.Clamp(elem,0,2);radius=boss?1.9f:.72f;
   mat=new Material(Shader.Find("Sprites/Default"));mat.color=RealmGame.ElementColors[element];
   motes=new Transform[3];
   for(int i=0;i<3;i++){
    var m=GameObject.CreatePrimitive(PrimitiveType.Cube);var c=m.GetComponent<Collider>();if(c)Destroy(c);
    m.transform.SetParent(transform,false);m.transform.localScale=Vector3.one*(boss?.16f:.075f);
    var renderer=m.GetComponent<Renderer>();renderer.sharedMaterial=mat;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
    motes[i]=m.transform;
   }
  }
  void OnDestroy(){if(mat)Destroy(mat);}
  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing)return;
float t=g.Elapsed*(element==1?.5f:element==2?1f:.8f);
    for(int i=0;i<motes.Length;i++){if(!motes[i])continue;float a=t+i*2.0944f;motes[i].localPosition=new Vector3(Mathf.Cos(a)*radius,1f+Mathf.Sin(a*1.1f)*.34f,Mathf.Sin(a)*radius);motes[i].localRotation=Quaternion.Euler(t*40f+i*20f,t*60f,0);}
  }
 }
 // Directional hit reaction for rigged/static enemy visuals: the model child
 // leans and twists away from the blow, sized by the damage weight, then eases
 // back. Composes with EnemyIdleMotion (which drives the holder) and with the
 // Animator (which drives bones, not the model root). Primitive fallbacks skip
 // it — their child transforms are loose primitive shapes.
 public class EnemyFlinch:MonoBehaviour {
  Transform body;Quaternion rest;Vector3 leanAxis;float lean,twist;bool dirty;Enemy enemy;
  // Body language ported from the open world's OpenWorldEnemies.BodyFeel (visual only: no AI timer, damage or range
  // changes). A spring on the forward axis: the wind-up leans back (anticipation) and holds; the strike releases it
  // into a forward kick that overshoots past upright and settles (follow-through). Driven from the enemy's own state
  // (Telegraphing -> Striking), so every family and guardian gets it without per-attack hooks. BodyFeel=false = off.
  public static bool BodyFeel=true;
  public static int Windups{get;private set;}
  public static int Strikes{get;private set;}
  float pitch,pitchVel,anticipate;bool wasWindup;
  void Start(){
   enemy=GetComponentInParent<Enemy>();
   if(enemy&&enemy.Visual&&transform.childCount>0){
    body=transform.GetChild(0);rest=body.localRotation;
   }
  }
  public void Startle(){if(BodyFeel&&body)pitchVel-=95f;}
  public void Hit(Vector3 knockDir,float weight,bool boss){
   if(!body)return;
   Vector3 dir=new Vector3(knockDir.x,0,knockDir.z);
   if(dir.sqrMagnitude<.01f)dir=-transform.forward;
   dir.Normalize();
   // Rotate about the axis perpendicular to up and the knock direction so the
   // body's top tips along the blow; frame/sign independent.
   leanAxis=transform.InverseTransformDirection(Vector3.Cross(Vector3.up,dir)).normalized;
   lean=Mathf.Clamp(weight*(boss?1.6f:3.2f),4f,boss?30f:22f);
   Vector3 local=transform.InverseTransformDirection(dir);
   twist=(local.x>=0f?1f:-1f)*Mathf.Clamp(7f+weight*2.2f,7f,boss?30f:24f);
   anticipate=0f;dirty=true;
  }
  void LateUpdate(){
   if(!body)return;
   if(enemy&&enemy.Health<=0){if(dirty){body.localRotation=rest;dirty=false;}lean=0;twist=0;pitch=pitchVel=anticipate=0;wasWindup=false;return;}
   float dt=Time.deltaTime;
   if(BodyFeel&&enemy){
    bool windup=enemy.Telegraphing;
    // Bosses carry their mass: smaller arcs. Wind-up leans back; the strike kicks forward.
    if(windup&&!wasWindup){anticipate=enemy.Boss?3.5f:7f;Windups++;}
    if(!windup&&wasWindup){anticipate=0f;if(enemy.Striking){pitchVel+=enemy.Boss?55f:120f;Strikes++;}}
    wasWindup=windup;
   }else anticipate=0f;
   // Under-damped spring toward the target (overshoot = follow-through).
   float target=-anticipate;
   pitchVel+=((target-pitch)*150f-pitchVel*13f)*dt;pitch+=pitchVel*dt;
   if(Mathf.Abs(pitch)<.02f&&Mathf.Abs(pitchVel)<.05f&&anticipate==0f){pitch=0f;pitchVel=0f;}
   bool moving=lean>.05f||Mathf.Abs(twist)>.05f||pitch!=0f;
   if(moving){
    lean=Mathf.MoveTowards(lean,0f,dt*(lean*7f+22f));
    twist=Mathf.MoveTowards(twist,0f,dt*(Mathf.Abs(twist)*7f+26f));
    var pitchAxis=enemy?transform.InverseTransformDirection(enemy.transform.right):Vector3.right;
    // Axes are in the holder (parent) frame, so they pre-multiply the rest pose (correct for rotated imports too).
    body.localRotation=Quaternion.AngleAxis(twist,Vector3.up)*Quaternion.AngleAxis(lean,leanAxis)*Quaternion.AngleAxis(pitch,pitchAxis)*rest;
    dirty=true;
   }else if(dirty){body.localRotation=rest;dirty=false;}
  }
 }
 // The new families are static showcase meshes (no skeleton), so the visual gets
 // a cheap procedural idle: a breathing bob and a slow sway around its facing.
 public class EnemyIdleMotion:MonoBehaviour {
  Transform visual;float phase,facing;
  public void Setup(float yaw){facing=yaw;}
  void Start(){var e=GetComponent<Enemy>();visual=e&&e.Visual?e.Visual.transform:null;phase=Random.value*6.283f;}
  void Update(){
   if(!visual)return;var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing)return;
   float t=g.Elapsed+phase;
visual.localPosition=new Vector3(0,Mathf.Sin(t*1.1f)*.02f,0);
    visual.localRotation=Quaternion.Euler(Mathf.Sin(t*.7f)*1f,facing+Mathf.Sin(t*.45f)*3f,0);
   }
  }
  // Kind 15's mesh carries a real armature (15 bones, no Animator and no clips),
  // so its limbs are posed procedurally: walk swing, idle breath, overhead
  // strike. Each bone is driven in world space about the enemy's lateral axis,
  // relative to the rest pose captured at spawn — bone-local axes never matter,
  // so Blender roll is irrelevant. Death is untouched: with no Animator,
  // EnemyDeathFall still tips the whole visual over.
  public class SkeletonLimbMotion:MonoBehaviour {
   CharacterVisual visual;Enemy enemy;
   Transform[] db;Quaternion[] drest;float[] dcur;
   int iHips=-1,iSpine=-1,iChest=-1,iHead=-1,iUaL=-1,iUaR=-1,iFaL=-1,iFaR=-1,iThL=-1,iThR=-1,iShL=-1,iShR=-1;
   int iWuL=-1,iWuR=-1,iWlL=-1,iWlR=-1;
   float signL=1f,signR=-1f;
   string fUaL="upperarm.L",fUaR="upperarm.R",fWuL=null,fWlL=null,fWuR=null,fWlR=null;
   public void Setup(CharacterVisual v){visual=v;}
   // Rigged families reuse this driver with their own bone names (upper_arm.*
   // instead of upperarm.*, plus optional wing chains for the Ember Demon).
   public void Setup(CharacterVisual v,string uaL,string uaR,string wul,string wll,string wur,string wlr){
    visual=v;fUaL=uaL;fUaR=uaR;fWuL=wul;fWlL=wll;fWuR=wur;fWlR=wlr;
   }
   public static Transform FindDeep(Transform t,string n){
    if(!t)return null;if(t.name==n)return t;
    for(int i=0;i<t.childCount;i++){var f=FindDeep(t.GetChild(i),n);if(f)return f;}
    return null;
   }
   void AddBone(System.Collections.Generic.List<Transform> found,System.Collections.Generic.List<Quaternion> rests,out int idx,params string[] names){
    Transform b=null;
    if(visual){
     for(int i=0;i<names.Length;i++){
      if(string.IsNullOrEmpty(names[i]))continue;
      b=FindDeep(visual.transform,names[i]);
      if(b)break;
     }
    }
    if(!b){idx=-1;return;}
    idx=found.Count;found.Add(b);rests.Add(b.localRotation);
   }
   void Start(){
    enemy=GetComponent<Enemy>();
    if(!visual)return;
    var found=new System.Collections.Generic.List<Transform>();
    var rests=new System.Collections.Generic.List<Quaternion>();
    AddBone(found,rests,out iHips,"hips","root.x","pelvis","Hip","Root");
    AddBone(found,rests,out iSpine,"spine","spine_01.x","Spine1");
    AddBone(found,rests,out iChest,"chest","spine_02.x","spine_03.x","Spine2");
    AddBone(found,rests,out iHead,"head","head.x","Head");
    AddBone(found,rests,out iUaL,fUaL,"upperarm.L","upper_arm.L","arm_stretch.l","arm_twist.l");
    AddBone(found,rests,out iUaR,fUaR,"upperarm.R","upper_arm.R","arm_stretch.r","arm_twist.r");
    AddBone(found,rests,out iFaL,"forearm.L","lower_arm.L","forearm_stretch.l","forearm_twist.l");
    AddBone(found,rests,out iFaR,"forearm.R","lower_arm.R","forearm_stretch.r","forearm_twist.r");
    AddBone(found,rests,out iThL,"thigh.L","thigh_stretch.l","thigh_twist.l");
    AddBone(found,rests,out iThR,"thigh.R","thigh_stretch.r","thigh_twist.r");
    AddBone(found,rests,out iShL,"shin.L","leg_stretch.l","leg_twist.l","calf.L");
    AddBone(found,rests,out iShR,"shin.R","leg_stretch.r","leg_twist.r","calf.R");
    if(fWuL!=null)AddBone(found,rests,out iWuL,fWuL);if(fWuR!=null)AddBone(found,rests,out iWuR,fWuR);
    if(fWlL!=null)AddBone(found,rests,out iWlL,fWlL);if(fWlR!=null)AddBone(found,rests,out iWlR,fWlR);
    db=found.ToArray();drest=rests.ToArray();dcur=new float[db.Length];
    if(iUaL>=0&&iFaL>=0&&db[iUaL]&&db[iFaL]){
     Vector3 dirL=db[iFaL].position-db[iUaL].position;
     signL=Vector3.Dot(dirL,transform.right)<0?1f:-1f;
    }
    if(iUaR>=0&&iFaR>=0&&db[iUaR]&&db[iFaR]){
     Vector3 dirR=db[iFaR].position-db[iUaR].position;
     signR=Vector3.Dot(dirR,transform.right)>0?-1f:1f;
    }
   }
   void LateUpdate(){
    if(db==null||visual==null)return;var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing)return;
    if(enemy&&enemy.Health<=0)return;
    float dt=Time.deltaTime,t=g.Elapsed;
    string st=visual.CurrentState;
    float amp=st=="walk"||st=="run"?1f:0.12f;
    float w=t*7f;
    Vector3 lat=transform.right;
    bool attacking=st=="attack_1";
    float thLT=0.42f*Mathf.Sin(w)*amp,thRT=-0.42f*Mathf.Sin(w)*amp;
    float bendL=(0.15f+0.35f*Mathf.Max(0f,Mathf.Sin(w+2.2f)))*amp;
    float bendR=(0.15f+0.35f*Mathf.Max(0f,Mathf.Sin(w+Mathf.PI+2.2f)))*amp;
    float uaLT=-thLT*0.7f,uaRT=attacking?-2.4f:-thRT*0.7f;
    float faLT=uaLT-0.45f+0.1f*Mathf.Sin(w-0.7f)*amp;
    float faRT=attacking?-2.9f:uaRT-0.45f+0.1f*Mathf.Sin(w+Mathf.PI-0.7f)*amp;
    Apply(iHips,0.06f*Mathf.Sin(w)*amp,Vector3.up,dt);
    Apply(iSpine,-0.06f-0.02f*Mathf.Sin(t*1.7f),lat,dt);
    Apply(iChest,-0.03f*Mathf.Sin(t*1.7f+0.5f),lat,dt);
    Apply(iHead,0.05f*Mathf.Sin(t*1.7f+1f),lat,dt);
    Apply(iThL,thLT,lat,dt);Apply(iShL,thLT+bendL,lat,dt);
    Apply(iThR,thRT,lat,dt);Apply(iShR,thRT+bendR,lat,dt);
    float droopL=68f*signL;
    float droopR=(attacking?12f:68f)*signR;
    ApplyArm(iUaL,droopL,uaLT,dt);
    ApplyArm(iUaR,droopR,uaRT,dt);
    Apply(iFaL,faLT,lat,dt);
    Apply(iFaR,faRT,lat,dt);
    if(iWuL>=0||iWuR>=0){
     Vector3 fwd=transform.forward;
     float flap=Mathf.Sin(t*3.4f+1f)*0.5f*amp+(attacking?0.55f:0.12f);
     Apply(iWuL,flap,fwd,dt);Apply(iWlL,flap*1.35f+0.15f,fwd,dt);
     Apply(iWuR,-flap,fwd,dt);Apply(iWlR,-flap*1.35f-0.15f,fwd,dt);
    }
   }
   void ApplyArm(int i,float droop,float swing,float dt){
    if(i<0||i>=db.Length)return;
    float c=dcur[i]+(swing-dcur[i])*Mathf.Min(1f,dt*12f);
    dcur[i]=c;
    var b=db[i];
    Quaternion parentWorld=b.parent?b.parent.rotation:transform.rotation;
    Quaternion basePose=parentWorld*drest[i];
    Quaternion droopRot=Quaternion.AngleAxis(droop,transform.forward);
    Quaternion swingRot=Quaternion.AngleAxis(c*Mathf.Rad2Deg,transform.right);
    b.rotation=swingRot*droopRot*basePose;
   }
   void Apply(int i,float target,Vector3 axis,float dt){
    if(i<0||i>=db.Length)return;
    float c=dcur[i]+(target-dcur[i])*Mathf.Min(1f,dt*12f);
    dcur[i]=c;
    var b=db[i];
    Quaternion parentWorld=b.parent?b.parent.rotation:transform.rotation;
    b.rotation=Quaternion.AngleAxis(c*Mathf.Rad2Deg,axis)*(parentWorld*drest[i]);
   }
  }
  // The spider pack ships only a rig (35 bones), no animation takes. Its 8 legs
  // are split into 4 mirrored Box chains under Dummy02; drive them procedurally
  // with a metachronal travel wave (rear→front, alternating sides) — the same
  // no-Animator approach as kinds 16/17, so idle flutter, walk scuttle and the
  // attack lunge all read from the shared CurrentState, and death tip-over is
  // untouched.
  public class SpiderLimbMotion:MonoBehaviour {
   CharacterVisual visual;Enemy enemy;
   string[,] legs=new string[4,3]{{"Box09","Box10","Box11"},{"Box20","Box18","Box19"},{"Box25","Box22","Box23"},{"Box26","Box21","Box24"}};
   string[,] mir=new string[4,3]{{"Box31","Box28","Box29"},{"Box35","Box32","Box36"},{"Box37","Box33","Box34"},{"Box38","Box27","Box30"}};
   Transform[] lb;Quaternion[] lrest;float[] lcur;
   Transform hub;Vector3 hubRest;
   public void Setup(CharacterVisual v){visual=v;}
   void Start(){
    enemy=GetComponent<Enemy>();
    if(!visual)return;
    lb=new Transform[24];lrest=new Quaternion[24];lcur=new float[24];
    int k=0;
    for(int s=0;s<4;s++){
     for(int j=0;j<3;j++){AddBone(ref k,legs[s,j]);AddBone(ref k,mir[s,j]);}
    }
    if(k<24)System.Array.Resize(ref lb,k);
    hub=SkeletonLimbMotion.FindDeep(visual.transform,"Dummy02");
    if(hub)hubRest=hub.localPosition;else hubRest=Vector3.zero;
   }
   void AddBone(ref int k,string n){
    var b=visual?SkeletonLimbMotion.FindDeep(visual.transform,n):null;
    if(!b)return;
    lb[k]=b;lrest[k]=b.localRotation;k++;
   }
   void LateUpdate(){
    if(lb==null||visual==null)return;var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing)return;
    if(enemy&&enemy.Health<=0)return;
    float t=g.Elapsed;
    string st=visual.CurrentState;
    bool attacking=st=="attack_1";
    float amp=st=="walk"||st=="run"||attacking?1f:0.22f;
    // Rear-to-front metachronal wave: each successive leg lags the one behind,
    // and mirrored sides alternate so it reads as a true scuttle.
    float wave=(attacking?5.2f:6.4f)*t;
    for(int s=0;s<4;s++){
     float ph=-(s*(Mathf.PI/2f))+(attacking?Mathf.PI*0.35f:0f);
     for(int m=0;m<3;m++){
      int i=s*3+m;
      if(lb[i]==null)continue;
      float delay=(m==0?0f:m==1?.22f:.4f);
      float stride=(m==0?0.75f:m==1?.4f:-0.2f)*(attacking?1.35f:Mathf.Min(1f,0.4f+Mathf.Abs(Mathf.Sin(t*1.2f))*0.6f));
      float ang=Mathf.Sin(wave+ph+delay)*stride*amp+m/3f*0.06f*Mathf.Sin(t*1.7f+ph);
      Apply(i,ang*Mathf.Rad2Deg,transform.right,Time.deltaTime);
      // Tip bones trail with the same wave plus a soft landing curl.
      if(m==2)Apply(i,ang*Mathf.Rad2Deg*0.5f-0.08f,Vector3.up,Time.deltaTime);
     }
    }
    if(hub)hub.localPosition=Vector3.Lerp(hub.localPosition,hubRest+Vector3.up*(Mathf.Sin(t*2.1f)*0.02f*amp),Mathf.Min(1f,Time.deltaTime*8f));
   }
   void Apply(int i,float target,Vector3 axis,float dt){
    if(i<0||i>=lb.Length||!lb[i])return;
    float c=lcur[i]+(target-lcur[i])*Mathf.Min(1f,dt*10f);
    lcur[i]=c;
    var b=lb[i];
    Quaternion parentWorld=b.parent?b.parent.rotation:transform.rotation;
    b.rotation=Quaternion.AngleAxis(c,axis)*(parentWorld*lrest[i]);
   }
  }

 // Guardian heralds stay with their guardian: if drift, carries or chase logic
 // takes one far from its master, it is returned to the warden's side. This
 // keeps boss adds in the fight (and in the arena) as designed.
 public sealed class HeraldLeash:MonoBehaviour {
  Enemy master;float cooldown;
  public void Setup(Enemy m){master=m;cooldown=1f;}
  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!master||master.Health<=0)return;
   if(cooldown>0f){cooldown-=Time.deltaTime;return;}
   if(Vector3.Distance(transform.position,master.transform.position)>14f){
    var body=GetComponent<Enemy>();if(body&&body.Health>0&&body.Grounded)body.WarpBody(master.transform.position+(Quaternion.Euler(0,Random.Range(0,360),0)*Vector3.forward*2.5f)+Vector3.up*.05f);
    cooldown=.5f;
   }
  }
 }
}
