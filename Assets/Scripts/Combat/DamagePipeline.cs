using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;

namespace ArenaAnimals.Combat
{
    public static class DamagePipeline
    {
        public static void Resolve(DamageContext ctx)
        {
            if (!ArenaWorld.IsAuthoritative || !ArenaWorld.Instance || !ArenaWorld.Instance.InCombat || ctx == null || !ctx.Target || !ctx.Target.IsAlive || ctx.Target.IsCarried || (ctx.Target.IsInvulnerable&&ctx.ActionId!=5&&ctx.ActionId!=20)) return;
            if(ctx.Target.ActiveProp&&ctx.Target.ActiveProp.Batch2.BeforeHit(ctx))return;
            ctx.FinalDamage = ctx.RawDamage*Mathf.Max(0,ctx.ChargePowerMultiplier);
            bool wasFlattened=ctx.Target.HasStatus(EAnimalStatus.Crushed);
            bool wasBurying=ctx.Target.Cat&&ctx.Target.Cat.IsBurying;
            ctx.KnockbackForce*=Mathf.Max(0,ctx.ChargePowerMultiplier);
            if(ctx.Attacker&&ctx.Attacker.Beetle&&ctx.Attacker.Beetle.IsInflated){ctx.FinalDamage*=ArenaAnimals.Config.AllStarCombatTuning.Current.InflateDamage;ctx.KnockbackForce*=ArenaAnimals.Config.AllStarCombatTuning.Current.InflateKnockback;}
            if((ctx.ActionId==0||ctx.ActionId==4)&&(ctx.RawDamage>0||ctx.KnockbackForce>0||ctx.StatusToApply!=EAnimalStatus.Normal))ctx.Target.RestChair?.Interrupt();
            if (ctx.CanBeBlocked && ctx.Target.HeldItem is IWeaponItem weapon && ctx.Target.Attack.IsBlocking && weapon.TryBlock(ctx.Target, ctx))
            {
                ctx.IsBlocked = true;
                ArenaVisuals.Ring(ctx.Target.transform.position, 1.4f, Color.cyan, .25f);
                return;
            }
            if(ctx.ActionId!=3)LuaCombatBridge.ApplyAnimalRules(ctx);
            if(ctx.ActionId==0)LuaCombatBridge.ApplyReactionMatrix(ctx);
            if (ctx.Attacker) LuaCombatBridge.RunCardDealDamageHooks(ctx);
            LuaCombatBridge.RunCardTakeDamageHooks(ctx);
            if(ctx.ActionId==3||ctx.ActionId==4){if(ctx.ActionId==4)ctx.FoodPhase=1;LuaCombatBridge.ApplyAnimalRules(ctx);}
            ctx.FinalDamage=Mathf.Max(0,ctx.FinalDamage);ctx.WasResolved=true;
            AnimalBeetlePassiveComp.OnResolvedContact(ctx);
            if(ctx.Target.Beetle&&ctx.Target.Beetle.IsInflated&&ctx.Attacker!=ctx.Target&&(ctx.Tags&EDamageTag.WallSlam)==0){ctx.KnockbackForce=0;ctx.HasVelocityOverride=false;ctx.StatusToApply=EAnimalStatus.Normal;ctx.StatusDuration=0;}
            if(ctx.Target.Cat&&(ctx.Tags&EDamageTag.Physical)!=0&&(ctx.RawDamage>0||ctx.KnockbackForce>0||ctx.HasVelocityOverride))ctx.Target.Cat.CancelBury();
            // Leech is based on damage that survived all target modifiers, including the half-HP cap.
            ctx.HealAttackerAmount+=Mathf.Min(ctx.Target.CurrentHp,ctx.FinalDamage)*Mathf.Max(0,ctx.LifeStealRatio);
            bool wake = ctx.Target.HasStatus(EAnimalStatus.Sleep) && (ctx.FinalDamage>0 || ctx.WakeTarget);
            if (ctx.Target.Panda && wake) ctx.Target.Panda.Wake(ctx.IsMelee);
            if(ctx.FinalDamage>0){ctx.Target.Carry?.InterruptCharge();ctx.Target.Cat?.OnHurt();if(ctx.FeedbackKind==EHitFeedbackKind.HeavyMelee||ctx.FeedbackKind==EHitFeedbackKind.Weapon)ctx.Target.Beetle?.BreakBall();}
            ctx.Target.Chaos?.BeforeHpApplied(ctx);
            // Fatal damage seats the actor outside the disk. Spill before that teleport,
            // after every damage modifier, so the loot remains at the real impact point.
            if(ctx.FinalDamage>0&&(ctx.FeedbackKind==EHitFeedbackKind.HeavyMelee||ctx.FeedbackKind==EHitFeedbackKind.Weapon||ctx.FeedbackKind==EHitFeedbackKind.WallSlam||ctx.FeedbackKind==EHitFeedbackKind.BodySlam)){ctx.Target.Beetle?.OnHeavyHit();ctx.Target.Squirrel?.Spill();}
            // A real impact can be absorbed by a lock-HP card while still breaking a cosmetic.
            if((ctx.FinalDamage>0||(ctx.RawDamage>0&&ctx.HealTargetAmount<=0))&&(ctx.FeedbackKind==EHitFeedbackKind.HeavyMelee||ctx.FeedbackKind==EHitFeedbackKind.Weapon||ctx.FeedbackKind==EHitFeedbackKind.WallSlam))ctx.Target.Hat?.BreakAccessories(ctx.KnockbackDirection); float before=ctx.Target.CurrentHp;
            // Commit contact decals before HP can eliminate/capture this actor for the podium.
            if(ctx.Attacker&&ctx.Attacker.Cat&&ctx.ItemConfigId==0&&ctx.ActionId==0&&ctx.ComboIndex>=1&&ctx.ComboIndex<=3&&ctx.RawDamage>0&&
                (ctx.FeedbackKind==EHitFeedbackKind.LightMelee||ctx.FeedbackKind==EHitFeedbackKind.HeavyMelee))ctx.Target.Stains?.AddCatScratch();
            if(ctx.Attacker&&ctx.Attacker.Panda&&ctx.ItemConfigId==0&&ctx.ActionId==0&&ctx.ComboIndex>=1&&ctx.ComboIndex<=3&&ctx.RawDamage>0&&
                (ctx.FeedbackKind==EHitFeedbackKind.LightMelee||ctx.FeedbackKind==EHitFeedbackKind.HeavyMelee))ctx.Target.Stains?.AddPandaPawPrint();
            if (ctx.FinalDamage > 0)
            {
                Vector3 koDir = ctx.KnockbackDirection;
                if (koDir.sqrMagnitude < .001f && ctx.Attacker) koDir = ctx.Target.transform.position - ctx.Attacker.transform.position;
                Vector3 koPoint = ctx.HitPoint.sqrMagnitude > .001f ? ctx.HitPoint : ctx.Target.transform.position;
                ArenaAnimals.Presentation.ArenaKoSlowMoController.SetPendingLethalContext(
                    ctx.Target.EntityId, ctx.Attacker ? ctx.Attacker.EntityId : 0, koPoint, koDir, ctx.KnockbackForce);
                ctx.Target.ApplyHpDelta(-ctx.FinalDamage);
                ArenaAnimals.Presentation.ArenaKoSlowMoController.ClearPendingLethalContext();
            }
            ctx.ActualDamage=Mathf.Max(0,before-ctx.Target.CurrentHp);before=ctx.Target.CurrentHp;
            if (ctx.HealTargetAmount > 0) ctx.Target.ApplyHpDelta(ctx.HealTargetAmount);
            ctx.ActualTargetHealing=Mathf.Max(0,ctx.Target.CurrentHp-before);
            if (ctx.HealAttackerAmount > 0 && ctx.Attacker)
            {before=ctx.Attacker.CurrentHp;ctx.Attacker.ApplyHpDelta(ctx.HealAttackerAmount);ctx.ActualAttackerHealing=Mathf.Max(0,ctx.Attacker.CurrentHp-before);}
            if(ctx.RestoreTargetStamina>0)ctx.Target.Stamina.Restore(ctx.RestoreTargetStamina);
            if (ctx.Target.IsAlive)
            {
                if(ctx.FoodMorphItemId!=0&&ctx.FoodMorphDuration>0)ctx.Target.BeginFoodMorph(ctx.FoodMorphItemId,ctx.FoodMorphDuration);
                if (Mathf.Abs(ctx.TargetScaleDelta) > .001f) ctx.Target.ApplyScaleDelta(ctx.TargetScaleDelta);
                if (ctx.StatusToApply != EAnimalStatus.Normal && ctx.StatusDuration > 0) ctx.Target.SetStatus(ctx.StatusToApply, ctx.StatusDuration);
                if (ctx.SpeedDuration > 0){if(ctx.ActionId==13)ctx.Target.StudyStatus?.ApplyWeakness(ctx.SpeedMultiplier,ctx.SpeedDuration);else ctx.Target.ApplySpeed(ctx.SpeedMultiplier, ctx.SpeedDuration);}
                if (ctx.WakeTarget && ctx.Target.Panda) ctx.Target.Panda.Wake(false);
                if (ctx.HasVelocityOverride && !(ctx.Target.Roguelike&&ctx.Target.Roguelike.PreventKnockback))
                {
                    // Lua may change the rebound, lock duration or stun before physics is applied.
                    ctx.Target.Body.linearVelocity = ctx.VelocityOverride;
                    ctx.Target.Movement.LoseControl(ctx.MotionLockDuration);
                    if(ctx.VelocityOverride.magnitude>=ArenaAnimals.Config.ArenaSessionTuning.Current.HeavyKnockbackThreshold)LuaCombatBridge.OnDodgeOrKnockback(ctx.Target,1);
                }
                ctx.Target.ApplyKnockback(ctx.KnockbackDirection, ctx.KnockbackForce);
                if(ctx.AdditionalUpwardVelocity>0&&ctx.KnockbackForce>0&&!ctx.Target.Body.isKinematic&&!(ctx.Target.Roguelike&&ctx.Target.Roguelike.PreventKnockback))
                    ctx.Target.Body.AddForce(Vector3.up*ctx.AdditionalUpwardVelocity,ForceMode.VelocityChange);
                if ((ctx.Tags & EDamageTag.Debt) != 0&&!ctx.SuppressDebt) ctx.Target.Debt.Attach(ArenaAnimals.Config.ConfigTables.Tuning.DebtDuration);
            }
            LuaCombatBridge.OnDamageResolved(ctx);
            if(ctx.ActionId==6&&ctx.FoodAccepted&&ctx.Target.IsAlive)ctx.Target.GetComponent<AnimalDigestionComp>()?.Burp();
            bool contact=ctx.FeedbackKind!=EHitFeedbackKind.None&&ctx.RawDamage>0&&ctx.HealTargetAmount<=0;
            if(contact||ctx.ActualDamage>0||ctx.ActualTargetHealing>0||ctx.ActualAttackerHealing>0||ctx.FeedbackKind==EHitFeedbackKind.WallSlam||ctx.FeedbackKind==EHitFeedbackKind.BodySlam)
            {
                Vector3 direction=ctx.KnockbackDirection;
                if(direction.sqrMagnitude<.001f&&ctx.Attacker)direction=ctx.Target.transform.position-ctx.Attacker.transform.position;
                EventBus.Instance.Publish(new HitFeedbackEvent{TargetId=ctx.Target.EntityId,AttackerId=ctx.Attacker?ctx.Attacker.EntityId:0,
                    Kind=ctx.FeedbackKind,ComboIndex=ctx.ComboIndex,Damage=ctx.ActualDamage,TargetHealing=ctx.ActualTargetHealing,AttackerHealing=ctx.ActualAttackerHealing,
                    PhysicalContact=contact,
                    Direction=direction.normalized,Position=ctx.HitPoint.sqrMagnitude>.001f?ctx.HitPoint:ctx.Target.transform.position,
                    AttackerPosition=ctx.Attacker?ctx.Attacker.VisualRig.HeadAnchor.position:Vector3.zero});
            }
            // Statistics observe resolved results only; they cannot modify the pipeline or physics.
            int sourceId=ctx.Attacker?ctx.Attacker.EntityId:0;
            if(sourceId>0&&sourceId!=ctx.Target.EntityId&&ctx.Target.IsAlive)
            {
                if(ctx.ItemConfigId==2001&&ctx.IsMelee&&ctx.StatusToApply==EAnimalStatus.Crushed)EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=sourceId,TargetId=ctx.Target.EntityId,Kind=EComedyMetric.ChairFlatten,Value=1});
                if(wasFlattened&&ctx.RawDamage>0&&ctx.KnockbackForce>0&&(ctx.Tags&EDamageTag.WallSlam)==0&&!(ctx.Target.Roguelike&&ctx.Target.Roguelike.PreventKnockback))EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=sourceId,TargetId=ctx.Target.EntityId,Kind=EComedyMetric.Frisbee,Value=1});
                if(ctx.ActionId==7&&ctx.KnockbackForce>0&&!(ctx.Target.Roguelike&&ctx.Target.Roguelike.PreventKnockback))EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=sourceId,TargetId=ctx.Target.EntityId,Kind=EComedyMetric.BurpHit,Value=1});
            }
            if(ctx.ActionId==2&&ctx.ActualTargetHealing>0)EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=ctx.Target.EntityId,Kind=EComedyMetric.ChairHeal,Value=ctx.ActualTargetHealing});
            // Legacy resolution observers already expect camera/paper feedback to be ready in this callback.
            EventBus.Instance.Publish(new DamageResolvedEvent { TargetId = ctx.Target.EntityId, AttackerId = ctx.Attacker ? ctx.Attacker.EntityId : 0,
                Damage = ctx.FinalDamage, Healing = ctx.HealTargetAmount, Tags = ctx.Tags,
                Position = (ctx.Tags & EDamageTag.WallSlam) != 0 ? ctx.HitPoint : ctx.Target.transform.position,HasHitFeedback=true });
            if ((ctx.Tags & EDamageTag.WallSlam) != 0)
                EventBus.Instance.Publish(new WallSlamFeedbackEvent { EntityId = ctx.Target.EntityId, Position = ctx.HitPoint });
            if(ctx.ActionId==9&&ctx.Target.IsAlive&&ctx.Target.Cat&&(!wasBurying||(ctx.Tags&EDamageTag.Physical)==0||ctx.FeedbackKind==EHitFeedbackKind.None))
            {
                var point=ctx.HitPoint.sqrMagnitude>.001f?ctx.HitPoint:ctx.Target.transform.position-ctx.KnockbackDirection*2;
                ctx.Target.Cat.TryBeginBury(null,point);
            }
            if(ctx.ActionId==10&&ctx.Target.IsAlive)ctx.Target.Beetle?.GrantNoCooldown(ArenaAnimals.Config.DurianComedyTuning.Current.BeetleNoCooldownDuration);
            if(ctx.ActionId==11&&ctx.Target.IsAlive)ctx.Target.Seagull?.BlockGlide(ArenaAnimals.Config.DurianComedyTuning.Current.GullGasBlockDuration);
        }
    }
}
