using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The only owner of the shop's cells, the decor on the floor and the tray, and its part of the save file.
    /// Every change checks first, then changes, then raises its events, so a listener always reads the new state.
    /// Rules: design/gdd/shop-layout.md; ADR-0005, sections 1 and 2. Main thread only.
    /// </summary>
    /// <example><code>
    /// var layout = new ShopLayout(maps, catalog, sharedTuning, json, log);
    /// layout.SetNewGame();
    /// layout.AddToTray("decor_rug", 70);
    /// layout.PlaceFromTray(0, new Cell(5, 3), Facing.Deg0);
    /// </code></example>
    public sealed class ShopLayout : IShopLayoutRead, IShopLayoutEdit, IDecorTrayInbox, IDecorHearts, ISaveSection
    {
        /// <summary>The map of a new shop.</summary>
        public const string FirstMapId = "map_tier1";

        private const int SaveVersion = 1;
        private const int DegreesPerFacing = 90;
        private const int FacingCount = 4;

        private readonly Dictionary<string, ShopMap> _maps;
        private readonly IItemCatalog _catalog;
        private readonly ITuned<SharedTuning> _tuning;
        private readonly IJson _json;
        private readonly ILog _log;

        private readonly List<PlacedDecor> _placed = new List<PlacedDecor>();
        private readonly List<TrayItem> _tray = new List<TrayItem>();
        private readonly ReadOnlyCollection<PlacedDecor> _placedView;
        private readonly ReadOnlyCollection<TrayItem> _trayView;

        // Null until the game is loaded.
        private LayoutGrid _grid;
        private LayoutWays _ways;
        private int _nextId = 1;

        /// <summary>Makes a layout that has no map until it is loaded.</summary>
        /// <param name="maps">Every map of the game, <see cref="FirstMapId"/> among them.</param>
        /// <param name="catalog">Gives the size, the layer and the allowed cells of each item.</param>
        /// <param name="tuning">Read at each use.</param>
        /// <param name="json">Writes and reads the save data.</param>
        /// <param name="log">Where calls with an unknown number and repaired save data are reported.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        /// <exception cref="ArgumentException">Two maps have the same ID, or the first map is missing.</exception>
        /// <example><code>var layout = new ShopLayout(maps, catalog, sharedTuning, json, log);</code></example>
        public ShopLayout(
            IEnumerable<ShopMap> maps, IItemCatalog catalog, ITuned<SharedTuning> tuning, IJson json, ILog log)
        {
            if (maps == null) throw new ArgumentNullException(nameof(maps));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            _log = log ?? throw new ArgumentNullException(nameof(log));

            _maps = new Dictionary<string, ShopMap>(StringComparer.Ordinal);
            foreach (ShopMap map in maps)
            {
                if (!_maps.TryAdd(map.Id, map)) throw new ArgumentException($"Two maps have the ID {map.Id}");
            }

            if (!_maps.ContainsKey(FirstMapId)) throw new ArgumentException($"The map {FirstMapId} is missing");

            _placedView = _placed.AsReadOnly();
            _trayView = _tray.AsReadOnly();
        }

        /// <summary>The map the shop is on, or null before the game is loaded.</summary>
        /// <example><code>bool isBig = layout.MapId == ShopSize.BigMapId;</code></example>
        public string MapId => _grid?.Map.Id;

        /// <inheritdoc/>
        public int Width => _grid?.Map.Width ?? 0;

        /// <inheritdoc/>
        public int Depth => _grid?.Map.Depth ?? 0;

        /// <inheritdoc/>
        public IReadOnlyList<PlacedDecor> Placed => _placedView;

        /// <inheritdoc/>
        public IReadOnlyList<TrayItem> Tray => _trayView;

        /// <inheritdoc/>
        public ShopAnchors Anchors => LoadedMap.Anchors;

        /// <inheritdoc/>
        public string Key => "layout";

        /// <inheritdoc/>
        public int LoadOrder => 30;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => true;

        private ShopMap LoadedMap =>
            _grid?.Map ?? throw new InvalidOperationException("The shop layout is not loaded yet");

        /// <inheritdoc/>
        public event Action<DecorPlacedInfo> DecorPlaced;

        /// <inheritdoc/>
        public event Action<DecorMovedInfo> DecorMoved;

        /// <inheritdoc/>
        public event Action<DecorStowedInfo> DecorStowed;

        /// <inheritdoc/>
        public event Action<int> TrayChanged;

        /// <inheritdoc/>
        public event Action<MapChangedInfo> MapChanged;

        /// <summary>
        /// The layout is there, and everything that loads after it can ask where things stand. Raised once.
        /// </summary>
        /// <example><code>layout.Loaded += tierShop.MoveIn;</code></example>
        public event Action Loaded;

        /// <inheritdoc/>
        public CellKind KindAt(Cell cell) => _grid?.KindAt(cell) ?? CellKind.Outside;

        /// <inheritdoc/>
        public bool HasStandingDecor(Cell cell) => PlacedIdAt(cell, DecorLayer.Standing) != 0;

        /// <inheritdoc/>
        public bool IsOpen(Cell cell) =>
            _grid != null && _grid.Map.Contains(cell) && _ways.IsOpen(cell.X + cell.Z * _grid.Map.Width);

        /// <inheritdoc/>
        public int PlacedIdAt(Cell cell, DecorLayer layer) => _grid?.PlacedIdAt(cell, layer) ?? 0;

        /// <inheritdoc/>
        public bool IsValid(string decorId, Cell origin, Facing facing, int ignorePlacedId = 0) =>
            _grid != null
            && _catalog.TryGetDecor(decorId, out DecorDef decor)
            && Check(decor, origin, facing, ignorePlacedId) == LayoutFail.None;

        /// <inheritdoc/>
        public Cell WorldToCell(Vector2 floor) => LoadedMap.WorldToCell(floor);

        /// <inheritdoc/>
        public Vector2 CellCenter(Cell cell) => LoadedMap.CellCenter(cell);

        /// <inheritdoc/>
        public int OwnedCount(string decorId)
        {
            int count = 0;
            for (int i = 0; i < _placed.Count; i++)
            {
                if (_placed[i].DecorId == decorId) count++;
            }

            for (int i = 0; i < _tray.Count; i++)
            {
                if (_tray[i].DecorId == decorId) count++;
            }

            return count;
        }

        /// <inheritdoc/>
        public LayoutResult AddToTray(string decorId, int pricePaid)
        {
            if (_grid == null) return Refuse(LayoutFail.NotLoaded);
            if (_placed.Count + _tray.Count >= _tuning.Value.MaxOwnedDecor) return Refuse(LayoutFail.TooManyOwned);
            if (!_catalog.TryGetDecor(decorId, out DecorDef decor))
            {
                _log.Error($"Layout: no decor {decorId} to put in the tray");
                return Refuse(LayoutFail.UnknownId);
            }

            if (pricePaid < 0)
            {
                _log.Error($"Layout: {decorId} cannot cost {pricePaid}, kept as 0");
            }

            _tray.Add(new TrayItem(decor.Id, Math.Max(pricePaid, 0)));
            TrayChanged?.Invoke(_tray.Count);
            return Accept(0);
        }

        /// <inheritdoc/>
        public LayoutResult PlaceFromTray(int trayIndex, Cell origin, Facing facing)
        {
            if (_grid == null) return Refuse(LayoutFail.NotLoaded);
            if (trayIndex < 0 || trayIndex >= _tray.Count) return Refuse(LayoutFail.BadTrayIndex);

            TrayItem item = _tray[trayIndex];
            DecorDef decor = GetDecor(item.DecorId);
            LayoutFail fail = Check(decor, origin, facing, 0);
            if (fail != LayoutFail.None) return Refuse(fail);

            var piece = new PlacedDecor(_nextId, item.DecorId, origin, facing, item.PricePaid, _tuning.Value.NewHearts);
            _nextId++;
            _tray.RemoveAt(trayIndex);
            _grid.Fill(decor, origin, facing, piece.Id);
            _ways.Update();

            // The highest number so far, so the list stays in order.
            _placed.Add(piece);

            DecorPlaced?.Invoke(new DecorPlacedInfo(piece, true));
            TrayChanged?.Invoke(_tray.Count);
            return Accept(piece.Id);
        }

        /// <inheritdoc/>
        public LayoutResult Move(int placedId, Cell origin, Facing facing)
        {
            LayoutResult found = Find(placedId, "move", out int index);
            return found.Ok ? Change(index, origin, facing) : found;
        }

        /// <inheritdoc/>
        public LayoutResult Rotate(int placedId)
        {
            LayoutResult found = Find(placedId, "turn", out int index);
            if (!found.Ok) return found;

            PlacedDecor piece = _placed[index];
            return Change(index, piece.Origin, (Facing)(((int)piece.Facing + 1) % FacingCount));
        }

        /// <inheritdoc/>
        public LayoutResult Stow(int placedId)
        {
            LayoutResult found = Find(placedId, "put away", out int index);
            if (!found.Ok) return found;

            PlacedDecor piece = _placed[index];
            _placed.RemoveAt(index);
            _grid.Fill(GetDecor(piece.DecorId), piece.Origin, piece.Facing, 0);
            _ways.Update();
            _tray.Add(new TrayItem(piece.DecorId, piece.PricePaid));

            DecorStowed?.Invoke(new DecorStowedInfo(piece));
            TrayChanged?.Invoke(_tray.Count);
            return found;
        }

        /// <inheritdoc/>
        public LayoutResult RemoveFromTray(int trayIndex)
        {
            if (_grid == null) return Refuse(LayoutFail.NotLoaded);
            if (trayIndex < 0 || trayIndex >= _tray.Count) return Refuse(LayoutFail.BadTrayIndex);

            _tray.RemoveAt(trayIndex);
            TrayChanged?.Invoke(_tray.Count);
            return Accept(0);
        }

        /// <inheritdoc/>
        public void SpendHeart(int placedId)
        {
            if (!Find(placedId, "take a heart off", out int index).Ok) return;

            PlacedDecor piece = _placed[index];
            _placed[index] = new PlacedDecor(
                piece.Id, piece.DecorId, piece.Origin, piece.Facing, piece.PricePaid,
                Math.Max(piece.HeartsLeft - 1, 0));
        }

        /// <inheritdoc/>
        public string Capture() => _json.Write(new LayoutSaveData
        {
            v = SaveVersion,
            map = LoadedMap.Id,
            width = Width,
            depth = Depth,
            next_id = _nextId,
            placed = _placed.Select(piece => new PlacedSaveData
            {
                id = piece.Id,
                item = piece.DecorId,
                x = piece.Origin.X,
                z = piece.Origin.Z,
                dir = (int)piece.Facing * DegreesPerFacing,
                paid = piece.PricePaid,
                hearts = piece.HeartsLeft,
            }).ToArray(),
            tray = _tray.Select(item => new TraySaveData { item = item.DecorId, paid = item.PricePaid }).ToArray(),
        });

        /// <summary>
        /// Reads the save data and repairs what no longer fits: see design/gdd/shop-layout.md, Edge Cases. Returns
        /// false and changes nothing for bad JSON, an unknown version, data without a map ID, or when a layout is
        /// already loaded. Raises no event. Decor the game no longer has is refunded in <paramref name="report"/>.
        /// </summary>
        /// <example><code>if (!layout.TryRestore(json, report)) layout.SetDamaged();</code></example>
        public bool TryRestore(string json, LoadReport report)
        {
            if (_grid != null
                || !_json.TryRead(json, out LayoutSaveData data)
                || data.v != SaveVersion
                || string.IsNullOrEmpty(data.map))
            {
                return false;
            }

            var loader = new LayoutLoader(FindSavedMap(data), _catalog, _tuning.Value.NewHearts, report);
            loader.Load(data);
            Use(loader.Grid);
            _nextId = loader.NextId;
            _placed.AddRange(loader.Placed);
            _tray.AddRange(loader.Tray);
            Loaded?.Invoke();
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            if (_grid != null)
            {
                _log.Error("Layout: already loaded, a new shop would lose the decor");
                return;
            }

            Use(new LayoutGrid(_maps[FirstMapId]));
            Loaded?.Invoke();
        }

        /// <inheritdoc/>
        public void SetDamaged() => SetNewGame();

        /// <summary>
        /// Puts the shop on another map. Every piece keeps its place in the world, and goes to the tray when that place
        /// is gone. Rules: design/gdd/shop-layout.md, core rule 9.
        /// </summary>
        /// <param name="mapId">A map from the constructor.</param>
        /// <returns>False when the game is not loaded, there is no such map, or the shop is on it already.</returns>
        /// <example><code>layout.TryChangeMap("map_tier2");</code></example>
        public bool TryChangeMap(string mapId)
        {
            if (_grid == null || mapId == MapId) return false;
            if (!_maps.TryGetValue(mapId, out ShopMap map))
            {
                _log.Error($"Layout: no map {mapId}");
                return false;
            }

            var grid = new LayoutGrid(map);
            var stowed = new List<DecorStowedInfo>();
            var kept = new List<PlacedDecor>(_placed.Count);
            foreach (PlacedDecor piece in _placed)
            {
                DecorDef decor = GetDecor(piece.DecorId);
                var origin = new Cell(piece.Origin.X + map.Shift.X, piece.Origin.Z + map.Shift.Z);
                if (grid.Check(decor, origin, piece.Facing, 0) != LayoutFail.None)
                {
                    _tray.Add(new TrayItem(piece.DecorId, piece.PricePaid));
                    stowed.Add(new DecorStowedInfo(piece));
                    continue;
                }

                grid.Fill(decor, origin, piece.Facing, piece.Id);
                kept.Add(new PlacedDecor(
                    piece.Id, piece.DecorId, origin, piece.Facing, piece.PricePaid, piece.HeartsLeft));
            }

            _placed.Clear();
            _placed.AddRange(kept);
            Use(grid);
            MapChanged?.Invoke(new MapChangedInfo(mapId, stowed.AsReadOnly(), _tray.Count));
            return true;
        }

        private void Use(LayoutGrid grid)
        {
            _grid = grid;
            _ways = new LayoutWays(grid);
        }

        private LayoutFail Check(DecorDef decor, Cell origin, Facing facing, int ignoredId)
        {
            LayoutFail fail = _grid.Check(decor, origin, facing, ignoredId);
            if (fail != LayoutFail.None) return fail;
            return _ways.StayOpen(decor, origin, facing, ignoredId) ? LayoutFail.None : LayoutFail.ClosesWay;
        }

        private static LayoutResult Accept(int placedId) => new LayoutResult(LayoutFail.None, placedId);

        private static LayoutResult Refuse(LayoutFail fail) => new LayoutResult(fail, 0);

        private ShopMap FindSavedMap(LayoutSaveData data)
        {
            if (!_maps.TryGetValue(data.map, out ShopMap map))
            {
                _log.Warning($"Layout: no map {data.map}, using {FirstMapId}");
                return _maps[FirstMapId];
            }

            if (map.Width != data.width || map.Depth != data.depth)
            {
                _log.Warning($"Layout: {map.Id} was {data.width} x {data.depth} when saved, now it is " +
                    $"{map.Width} x {map.Depth}");
            }

            return map;
        }

        private LayoutResult Find(int placedId, string action, out int index)
        {
            index = -1;
            if (_grid == null) return Refuse(LayoutFail.NotLoaded);

            for (int i = 0; i < _placed.Count; i++)
            {
                if (_placed[i].Id == placedId)
                {
                    index = i;
                    return Accept(placedId);
                }
            }

            _log.Error($"Layout: cannot {action} piece {placedId}, there is none");
            return Refuse(LayoutFail.UnknownId);
        }

        private LayoutResult Change(int index, Cell origin, Facing facing)
        {
            PlacedDecor before = _placed[index];
            DecorDef decor = GetDecor(before.DecorId);
            LayoutFail fail = Check(decor, origin, facing, before.Id);
            if (fail != LayoutFail.None) return Refuse(fail);

            int distance = Math.Max(
                Math.Abs(origin.X - before.Origin.X), Math.Abs(origin.Z - before.Origin.Z));
            int hearts = distance >= _tuning.Value.HeartMoveCells ? _tuning.Value.NewHearts : before.HeartsLeft;
            var after = new PlacedDecor(before.Id, before.DecorId, origin, facing, before.PricePaid, hearts);

            // Cleared first: the old and the new cells may overlap.
            _grid.Fill(decor, before.Origin, before.Facing, 0);
            _grid.Fill(decor, origin, facing, before.Id);
            _ways.Update();
            _placed[index] = after;

            DecorMoved?.Invoke(new DecorMovedInfo(before, after));
            return Accept(before.Id);
        }

        // Only items the catalog knows get into the lists, and the catalog never changes.
        private DecorDef GetDecor(string decorId) =>
            _catalog.TryGetDecor(decorId, out DecorDef decor)
                ? decor
                : throw new InvalidOperationException($"No decor {decorId} in the catalog");
    }
}
