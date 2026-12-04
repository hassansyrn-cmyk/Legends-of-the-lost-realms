using UnityEngine;

namespace LostRealms {
 // Style Rank (D -> C -> B -> A -> S -> SS): a 3.5s decaying action gauge
 // rewarded by mixing moves (light, finisher, charged, air, parry, dodge,
 // spells, reactions, grapple). Higher ranks amplify Burst gain, Gold drops
 // and combat music intensity; taking a hit drops one rank tier.
 public static class CombatStyle {
  public const float StyleHoldSeconds=3.5f,DecayPerSecond=18f,MaxPoints=120f;
  static readonly float[] Thresholds={0f,12f,28f,46f,66f,86f,104f};
  static readonly string[] Labels={"","D","C","B","A","S","SS"};
  static readonly string[] Subtitles={"","DETERMINED","CRUEL","BRUTAL","ANARCHIC","SUPREME","SOULBOUND"};
  static readonly Color[] Colors={
   Color.clear,
   new Color(.72f,.78f,.85f,1f),
   new Color(.42f,.88f,.62f,1f),
   new Color(.35f,.78f,1f,1f),
   new Color(.95f,.58f,.22f,1f),
   new Color(1f,.28f,.25f,1f),
   new Color(1f,.86f,.28f,1f)
  };
  static readonly float[] BurstMults={1f,1.10f,1.20f,1.30f,1.40f,1.50f,1.55f};
  static readonly float[] GoldMults={1f,1.10f,1.15f,1.25f,1.30f,1.40f,1.45f};

  static readonly string[] recentTags=new string[4];
  static int recentHead,recentCount;
  static float holdTimer;

  public static float Points{get;private set;}
  public static int RankIndex{get;private set;}
  public static int PeakRankIndex{get;private set;}
  public static string RankLabel=>Labels[RankIndex];
  public static string RankSubtitle=>Subtitles[RankIndex];
  public static Color RankColor=>Colors[RankIndex];
  public static float DecayFraction=>RankIndex==0?0f:Mathf.Clamp01(holdTimer/StyleHoldSeconds);
  public static float BurstGainMultiplier=>BurstMults[RankIndex];
  public static float GoldBonusMultiplier=>GoldMults[RankIndex];
  public static float MusicIntensity=>RankIndex/6f;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  public static void ResetRun(){
   Points=0f;RankIndex=0;PeakRankIndex=0;holdTimer=0f;
   recentHead=0;recentCount=0;
   for(int i=0;i<recentTags.Length;i++)recentTags[i]=null;
  }

  public static void Record(string tag,float basePoints=14f){
   if(basePoints<=0f)return;
   if(string.IsNullOrEmpty(tag))tag="light";
   int repeats=0;
   for(int i=0;i<recentCount;i++)if(recentTags[i]==tag)repeats++;
   float variety=repeats==0?1f:repeats==1?.55f:repeats==2?.25f:.10f;
   Points=Mathf.Clamp(Points+basePoints*variety,0f,MaxPoints);
   holdTimer=StyleHoldSeconds;
   recentTags[recentHead]=tag;
   recentHead=(recentHead+1)%recentTags.Length;
   if(recentCount<recentTags.Length)recentCount++;
   RecalculateRank();
  }

  public static void OnPlayerDamaged(){
   if(RankIndex<=0){Points=Mathf.Max(0f,Points-10f);holdTimer=Mathf.Min(holdTimer,1.5f);return;}
   int targetRank=Mathf.Max(0,RankIndex-1);
   Points=targetRank==0?0f:Thresholds[targetRank]+(Thresholds[targetRank+1]-Thresholds[targetRank])*.4f;
   RankIndex=targetRank;
   holdTimer=RankIndex>0?StyleHoldSeconds*.6f:0f;
  }

  public static void Tick(float dt){
   if(dt<=0f||Points<=0f)return;
   if(holdTimer>0f){holdTimer=Mathf.Max(0f,holdTimer-dt);return;}
   Points=Mathf.Max(0f,Points-DecayPerSecond*dt);
   RecalculateRank();
  }

  static void RecalculateRank(){
   int r=0;
   for(int i=Thresholds.Length-1;i>=1;i--){if(Points>=Thresholds[i]){r=i;break;}}
   RankIndex=r;
   if(r>PeakRankIndex)PeakRankIndex=r;
  }
 }
}
