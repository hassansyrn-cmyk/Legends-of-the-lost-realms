using UnityEngine;

namespace LostRealms {
 // Archetype AI behaviors (Phase 1):
 //  - Bulwark Screen (Kind 5/19/29): steps between casters/oracles and Aster.
 //  - Flankers (Kind 16/26): darts behind Aster while she is mid-swing.
 //  - Bomber (Kind 12): ticking fuse + friendly-fire detonation on blast or knockback collision.
 //  - Winged Demon (Kind 17): keeps grounded capsule intact while hovering Visually & firing swoop spreads.
 public partial class Enemy {
  bool affixShown,bomberTick1,bomberTick2,bomberExploded;
  float hoverOffset;

  public string AffixLabel(){
   if(Affix==0)return "";
   var sb=new System.Text.StringBuilder(32);
   void AddTag(string tag){if(sb.Length>0)sb.Append(" + ");sb.Append(tag);}
   if((Affix&1)!=0)AddTag("SHIELDED");
   if((Affix&2)!=0)AddTag("BURNING");
   if((Affix&4)!=0)AddTag("SWIFT");
   if((Affix&8)!=0)AddTag("VAMPIRIC");
   if((Affix&16)!=0)AddTag("ARMORED");
   return sb.ToString();
  }

  void ShowAffixBanner(){
   if(Boss||affixShown||Affix==0)return;
   affixShown=true;
   string label=AffixLabel();
   if(!string.IsNullOrEmpty(label))DamageTip.Show(transform.position+Vector3.up*2.2f,label,new Color(1f,.86f,.4f));
  }

  bool TryBulwarkScreenGoal(Vector3 playerPos,out Vector3 goal){
   goal=Vector3.zero;
   if(Kind!=5&&Kind!=19&&Kind!=29)return false;
   var g=RealmGame.I;if(g==null)return false;
   if(Vector3.Distance(transform.position,playerPos)>11.5f)return false;
   Enemy caster=null;float bestD=10f*10f;
   foreach(var ally in g.Enemies){
    if(!ally||ally==this||ally.Health<=0)continue;
    if(ally.Kind!=7&&ally.Kind!=13&&ally.Kind!=27&&ally.Kind!=30)continue;
    float d2=(ally.transform.position-transform.position).sqrMagnitude;
    if(d2<bestD){bestD=d2;caster=ally;}
   }
   if(!caster)return false;
   Vector3 dir=playerPos-caster.transform.position;dir.y=0;
   if(dir.sqrMagnitude<.05f)return false;
   goal=Clamp(caster.transform.position+dir.normalized*2.2f);
   return true;
  }

  bool TryFlankGoal(Hero hero,out Vector3 goal,out float speedMult){
   goal=Vector3.zero;speedMult=1f;
   if((Kind!=16&&Kind!=26)||HoldsToken||!hero||!hero.Attacking)return false;
   goal=Clamp(hero.transform.position-hero.transform.forward*2.1f);
   speedMult=1.32f;
   return true;
  }

  void TickBomberWindup(){
   if(Kind!=12)return;
   var g=RealmGame.I;if(g==null)return;
   if(!bomberTick1&&timer<=.55f){bomberTick1=true;g.TrapSound("warning",transform.position,3f,14f,.75f);Glow(new Color(1f,.5f,.1f),.18f);}
   if(!bomberTick2&&timer<=.24f){bomberTick2=true;g.TrapSound("warning",transform.position,3f,14f,1f);Glow(new Color(1f,.15f,.05f),.2f);}
  }

  void TickBomberKnockbackCollision(){
   if(Kind!=12||Health<=0||bomberExploded)return;
   if(pushRemaining<=0f&&!Airborne)return;
   var g=RealmGame.I;if(g==null)return;
   foreach(var other in g.Enemies){
    if(!other||other==this||other.Boss||other.Health<=0)continue;
    if((other.transform.position-transform.position).sqrMagnitude<1.8f*1.8f){
     BomberDetonate(true);
     ApplyDamage(Health);
     return;
    }
   }
  }

  void BomberDetonate(bool knockedImpact){
   if(bomberExploded)return;
   bomberExploded=true;
   var g=RealmGame.I;if(g==null)return;
   StrikeZone.Create(transform.position,2.7f,2,.05f);
   KenneyPuff.Burst(transform.position+Vector3.up*.6f,new Color(1f,.45f,.15f),18,1.4f);
   Vfx.Play("ga_vfx_Explosion_02",transform.position+Vector3.up*.5f,Quaternion.identity,1.15f);
   int hits=0;
   var snap=g.RentEnemySnapshot();
   try{for(int i=0;i<snap.Count;i++){
    var other=snap[i];if(!other||other==this||other.Boss||other.Health<=0)continue;
    Vector3 d=other.transform.position-transform.position;d.y=0;
    if(d.magnitude<3.2f){
     hits++;
     Vector3 dir=d.sqrMagnitude>.01f?d.normalized:transform.forward;
     other.ApplyDamage(4.5f);
     if(other.Health>0)other.Launch(dir,6.8f,1.4f);
    }
   }}finally{g.ReturnEnemySnapshot(snap);}
   if(hits>0||knockedImpact){
    DamageTip.Show(transform.position+Vector3.up*2.2f,"FRIENDLY BLAST!",new Color(1f,.62f,.2f));
    CombatStyle.Record("reaction",16f);
   }
  }

  void TickWingedHover(){
   if(Kind!=17||!Visual)return;
   var g=RealmGame.I;
   bool activeHover=g&&Health>0&&!Frozen&&state!=State.Recover&&state!=State.Dead&&(state==State.Notice||state==State.Windup||state==State.Attack);
   float targetY=activeHover?(.52f+.18f*Mathf.Sin(g.Elapsed*4.2f+Kind)):0f;
   hoverOffset=Mathf.MoveTowards(hoverOffset,targetY,Time.deltaTime*2.2f);
   var lp=Visual.transform.localPosition;
   Visual.transform.localPosition=new Vector3(lp.x,hoverOffset,lp.z);
  }
 }
}
