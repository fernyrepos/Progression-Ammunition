using RimWorld;
using Verse;
using Verse.AI;

namespace ProgressionAmmunition
{
    public class JobGiver_AutoReloadAmmo : ThinkNode_JobGiver
    {
        private const float ReloadPriority = 9.2f;

        public override float GetPriority(Pawn pawn)
        {
            return AmmoToReload(pawn) != null ? ReloadPriority : 0f;
        }

        public override Job TryGiveJob(Pawn pawn)
        {
            var comp = AmmoToReload(pawn);
            if (comp == null)
            {
                return null;
            }

            var recharger = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial), PathEndMode.Touch, TraverseParms.For(pawn), 9999f, t => t is Building_AmmoRecharger b && b.IsForbidden(pawn) is false && b.CanRecharge(comp) && pawn.CanReserve(b));
            if (recharger == null) return null;

            Job job = JobMaker.MakeJob(DefsOf.PA_ReloadAtBuilding, recharger);
            if (comp.parent != pawn.equipment?.Primary)
            {
                job.SetTarget(TargetIndex.B, comp.parent);
            }
            return job;
        }

        private static CompAmmo AmmoToReload(Pawn pawn)
        {
            if (!RefillUtility.DoesPawnUseAmmo(pawn))
                return null;

            if (pawn.Drafted || pawn.Faction != Faction.OfPlayer || pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) is false)
            {
                return null;
            }

            CompAmmo primaryComp = pawn.equipment?.Primary?.TryGetComp<CompAmmo>();
            if (NeedsReload(primaryComp))
            {
                return primaryComp;
            }

            if (ProgressionAmmunitionMod.settings.autoReloadInventoryWeapons is false)
            {
                return null;
            }

            ThingOwner<Thing> inventory = pawn.inventory?.innerContainer;
            if (inventory == null)
            {
                return null;
            }

            foreach (Thing item in inventory)
            {
                if (item.def.IsWeapon && item is ThingWithComps weapon)
                {
                    CompAmmo comp = weapon.TryGetComp<CompAmmo>();
                    if (NeedsReload(comp))
                    {
                        return comp;
                    }
                }
            }

            return null;
        }

        private static bool NeedsReload(CompAmmo comp)
        {
            return comp != null && comp.CurAmmo < comp.MaxAmmo && (float)comp.CurAmmo / comp.MaxAmmo <= comp.autoReloadThreshold;
        }
    }
}
