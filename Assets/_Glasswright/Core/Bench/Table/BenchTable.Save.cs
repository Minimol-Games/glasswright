using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    // D04 · guardar e retomar a mesa (HTML: serializar e _restaurar).
    public sealed partial class BenchTable
    {
        /// <summary>
        /// A mesa como está agora, com a câmera, a etapa e o relógio (HTML: b1 e serializar). A peça em movimento vai
        /// para onde ela está indo.
        /// </summary>
        public BenchTableSave Save(TableCamera camera, BenchStage stage, TableTimer timer)
        {
            var save = new BenchTableSave
            {
                // HTML: fase, S === "soldar" && !completo ? "montar" : S.
                Stage = stage == BenchStage.Prepare ? stage : Complete ? BenchStage.Solder : BenchStage.Assemble,
                Seconds = timer?.Seconds ?? 0,
                HomeZoom = HomeZoom,
                BigTableZoom = BigTableZoom,
                CameraZoom = camera != null ? math.floor(camera.TargetZoom * 1000 + .5) / 1000 : HomeZoom,
                CameraX = Tenth(camera?.TargetX ?? 0),
                CameraY = Tenth(camera?.TargetY ?? 0),
                ManualPile = ManualPile,
                GlassBoxOpen = GlassBoxOpen >= 1,
            };
            if (timer != null) save.Aids.AddRange(timer.Aids);
            save.Felts.AddRange(_felts.Select(ToSaved));
            Piles.SaveTo(save);
            foreach (var p in _pieces)
            {
                var at = p.Move?.To ?? p.Position;
                save.Pieces.Add(new SavedPiece
                {
                    X = Tenth(at.x), Y = Tenth(at.y), Rotation = p.Rotation, Back = p.Back, Placed = p.Placed,
                    Fixed = p.Fixed, Z = p.Z, Cluster = p.Placed || p.Pile != null ? null : p.Cluster,
                    Pile = p.Pile?.Id, HasDirt = p.Dirt != null,
                    Dirt = p.Dirt == null || p.Dirt.Clean ? null : p.Dirt.ToText(),
                });
            }
            return save;
        }

        /// <summary>
        /// Retoma a mesa guardada; false se ela é de outro corte (outro número de peças), e a mesa abre do começo (HTML:
        /// _restaurar). A sujeira guardada volta limpa quando a casa passou a fazer a limpeza.
        /// </summary>
        private bool TryResume(StainedGlass glass, BenchTableSave save)
        {
            if (save == null || save.Pieces.Count != _pieces.Count) return false;
            HomeZoom = save.HomeZoom > 0 ? save.HomeZoom : HomeZoom;
            BigTableZoom = save.BigTableZoom;
            _felts.AddRange(save.Felts.Select(FromSaved));
            Piles.Resume(save);
            for (var i = 0; i < _pieces.Count; i++)
            {
                var p = _pieces[i];
                var s = save.Pieces[i];
                p.Placed = s.Placed;
                p.Fixed = s.Fixed;
                p.Position = s.Placed ? p.Target : new double2(s.X, s.Y);
                p.Rotation = s.Rotation;
                p.Angle = s.Placed ? 0 : s.Rotation * math.PI_DBL / 2;
                p.Back = s.Back;
                p.Cluster = s.Cluster;
                p.Pile = s.Placed || s.Pile == null ? null : Piles.Find(s.Pile);
                p.Z = s.Z != 0 ? s.Z : i;
                if (s.HasDirt)
                {
                    p.Dirt = NewDirt(glass, p);
                    if (s.Dirt == null || _setup.DirtyCount == 0) p.Dirt.CleanAll();
                    else p.Dirt.FromText(s.Dirt);
                }
                MaxZ = math.max(MaxZ, p.Z + 1);
                // HTML: ftq_novoG, o próximo bloco vem depois do maior guardado.
                _lastCluster = math.max(_lastCluster, p.Cluster ?? 0);
            }
            ManualPile = save.ManualPile;
            if (Kind == CutKind.Structure) GlassBoxOpen = save.GlassBoxOpen || LeadNetworkComplete ? 1 : 0;
            if (_pieces.All(p => p.Placed))
            {
                // HTML: completo = true, acesa = 1, tCompleto = 1: a solda começa como na mesa que acabou de completar.
                Complete = true;
                CompleteTime = 1;
                Light = 1;
            }
            return true;
        }

        // HTML: a = o => Math.round(o * 10) / 10.
        private static double Tenth(double v) => math.floor(v * 10 + .5) / 10;

        internal static SavedRect ToSaved(double4 r) =>
            new SavedRect { X = Tenth(r.x), Y = Tenth(r.y), Width = Tenth(r.z), Height = Tenth(r.w) };

        internal static double4 FromSaved(SavedRect r) => new double4(r.X, r.Y, r.Width, r.Height);
    }
}
