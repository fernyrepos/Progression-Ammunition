using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProgressionAmmunition
{
    public class JobDriver_ReloadAtBuilding : JobDriver
    {
        private const TargetIndex BuildingInd = TargetIndex.A;
        private const TargetIndex WeaponInd = TargetIndex.B;
        private const int BaseReloadTicks = 300;

        private Building_AmmoRecharger Recharger => (Building_AmmoRecharger)job.GetTarget(BuildingInd).Thing;
        private ThingWithComps Weapon => job.GetTarget(WeaponInd).Thing as ThingWithComps ?? pawn.equipment?.Primary;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.GetTarget(BuildingInd), job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(BuildingInd);
            this.FailOn(() =>
            {
                var comp = Weapon?.TryGetComp<CompAmmo>();
                return comp == null || !Recharger.CanRecharge(comp);
            });

            yield return Toils_Goto.GotoThing(BuildingInd, PathEndMode.Touch);
            
            float reloadSpeed = pawn.GetStatValue(DefsOf.PA_AmmoRefillSpeed);
            int reloadTicks = Mathf.RoundToInt(BaseReloadTicks / Mathf.Max(reloadSpeed, 0.1f));

            var waitToil = Toils_General.Wait(reloadTicks, BuildingInd);
            waitToil.WithProgressBarToilDelay(BuildingInd);
            yield return waitToil;

            yield return Toils_General.Do(() =>
            {
                var comp = Weapon.TryGetComp<CompAmmo>();
                comp.RefillAmmo();
                comp.PlayReloadSound(pawn);
                Recharger.ConsumeAmmoRefill();
            });
        }

        public override string GetReport()
        {
            return "PA_ReportReloadingAtBuilding".Translate(Recharger.LabelCap);
        }
    }
}
