using System;
using System.Collections.Generic;

namespace Game.Gameplay.Content
{
    /// <summary>
    /// Master in-memory content registry holding all validated historical definitions.
    /// Completely decouples data configuration from simulation algorithms.
    /// </summary>
    public sealed class ContentRegistry
    {
        private static ContentRegistry _instance;
        public static ContentRegistry Instance => _instance ??= CreateWithDefaults();

        private readonly Dictionary<string, HistoricalTechnologyDefinition> _technologies = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HistoricalCropDefinition> _crops = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HistoricalMaterialDefinition> _materials = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HistoricalWorkshopDefinition> _workshops = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HistoricalInstitutionDefinition> _institutions = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HistoricalMilitaryUnitDefinition> _militaryUnits = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HistoricalBuildingDefinition> _buildings = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HistoricalMonumentDefinition> _monuments = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HistoricalTradeGoodDefinition> _tradeGoods = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HistoricalActorDefinition> _actors = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HistoricalEventDefinition> _events = new(StringComparer.OrdinalIgnoreCase);

        private readonly List<HistoricalTechnologyDefinition> _technologiesList = new(64);
        private readonly List<HistoricalCropDefinition> _cropsList = new(32);
        private readonly List<HistoricalMaterialDefinition> _materialsList = new(32);
        private readonly List<HistoricalWorkshopDefinition> _workshopsList = new(32);
        private readonly List<HistoricalInstitutionDefinition> _institutionsList = new(32);
        private readonly List<HistoricalMilitaryUnitDefinition> _militaryUnitsList = new(32);
        private readonly List<HistoricalBuildingDefinition> _buildingsList = new(32);
        private readonly List<HistoricalMonumentDefinition> _monumentsList = new(32);
        private readonly List<HistoricalTradeGoodDefinition> _tradeGoodsList = new(32);
        private readonly List<HistoricalActorDefinition> _actorsList = new(32);
        private readonly List<HistoricalEventDefinition> _eventsList = new(32);

        public int TechnologyCount => _technologies.Count;
        public int CropCount => _crops.Count;
        public int MaterialCount => _materials.Count;
        public int WorkshopCount => _workshops.Count;
        public int InstitutionCount => _institutions.Count;
        public int MilitaryUnitCount => _militaryUnits.Count;
        public int BuildingCount => _buildings.Count;
        public int MonumentCount => _monuments.Count;
        public int TradeGoodCount => _tradeGoods.Count;
        public int ActorCount => _actors.Count;
        public int EventCount => _events.Count;

        public IReadOnlyList<HistoricalTechnologyDefinition> AllTechnologies => _technologiesList;
        public IReadOnlyList<HistoricalCropDefinition> AllCrops => _cropsList;
        public IReadOnlyList<HistoricalMaterialDefinition> AllMaterials => _materialsList;
        public IReadOnlyList<HistoricalWorkshopDefinition> AllWorkshops => _workshopsList;
        public IReadOnlyList<HistoricalInstitutionDefinition> AllInstitutions => _institutionsList;
        public IReadOnlyList<HistoricalMilitaryUnitDefinition> AllMilitaryUnits => _militaryUnitsList;
        public IReadOnlyList<HistoricalBuildingDefinition> AllBuildings => _buildingsList;
        public IReadOnlyList<HistoricalMonumentDefinition> AllMonuments => _monumentsList;
        public IReadOnlyList<HistoricalTradeGoodDefinition> AllTradeGoods => _tradeGoodsList;
        public IReadOnlyList<HistoricalActorDefinition> AllActors => _actorsList;
        public IReadOnlyList<HistoricalEventDefinition> AllEvents => _eventsList;

        public void RegisterTechnology(HistoricalTechnologyDefinition tech)
        {
            _technologies[tech.Id] = tech;
            if (!_technologiesList.Contains(tech)) _technologiesList.Add(tech);
        }

        public void RegisterCrop(HistoricalCropDefinition crop)
        {
            _crops[crop.Id] = crop;
            if (!_cropsList.Contains(crop)) _cropsList.Add(crop);
        }

        public void RegisterMaterial(HistoricalMaterialDefinition mat)
        {
            _materials[mat.Id] = mat;
            if (!_materialsList.Contains(mat)) _materialsList.Add(mat);
        }

        public void RegisterWorkshop(HistoricalWorkshopDefinition ws)
        {
            _workshops[ws.Id] = ws;
            if (!_workshopsList.Contains(ws)) _workshopsList.Add(ws);
        }

        public void RegisterInstitution(HistoricalInstitutionDefinition inst)
        {
            _institutions[inst.Id] = inst;
            if (!_institutionsList.Contains(inst)) _institutionsList.Add(inst);
        }

        public void RegisterMilitaryUnit(HistoricalMilitaryUnitDefinition unit)
        {
            _militaryUnits[unit.Id] = unit;
            if (!_militaryUnitsList.Contains(unit)) _militaryUnitsList.Add(unit);
        }

        public void RegisterBuilding(HistoricalBuildingDefinition bld)
        {
            _buildings[bld.Id] = bld;
            if (!_buildingsList.Contains(bld)) _buildingsList.Add(bld);
        }

        public void RegisterMonument(HistoricalMonumentDefinition mon)
        {
            _monuments[mon.Id] = mon;
            if (!_monumentsList.Contains(mon)) _monumentsList.Add(mon);
        }

        public void RegisterTradeGood(HistoricalTradeGoodDefinition tg)
        {
            _tradeGoods[tg.Id] = tg;
            if (!_tradeGoodsList.Contains(tg)) _tradeGoodsList.Add(tg);
        }

        public void RegisterActor(HistoricalActorDefinition actor)
        {
            _actors[actor.ActorId] = actor;
            if (!_actorsList.Contains(actor)) _actorsList.Add(actor);
        }

        public void RegisterEvent(HistoricalEventDefinition evt)
        {
            _events[evt.EventId] = evt;
            if (!_eventsList.Contains(evt)) _eventsList.Add(evt);
        }

        public bool TryGetTechnology(string id, out HistoricalTechnologyDefinition tech) => _technologies.TryGetValue(id, out tech);
        public bool TryGetCrop(string id, out HistoricalCropDefinition crop) => _crops.TryGetValue(id, out crop);
        public bool TryGetMaterial(string id, out HistoricalMaterialDefinition mat) => _materials.TryGetValue(id, out mat);
        public bool TryGetWorkshop(string id, out HistoricalWorkshopDefinition ws) => _workshops.TryGetValue(id, out ws);
        public bool TryGetInstitution(string id, out HistoricalInstitutionDefinition inst) => _institutions.TryGetValue(id, out inst);
        public bool TryGetMilitaryUnit(string id, out HistoricalMilitaryUnitDefinition unit) => _militaryUnits.TryGetValue(id, out unit);
        public bool TryGetBuilding(string id, out HistoricalBuildingDefinition bld) => _buildings.TryGetValue(id, out bld);
        public bool TryGetMonument(string id, out HistoricalMonumentDefinition mon) => _monuments.TryGetValue(id, out mon);
        public bool TryGetTradeGood(string id, out HistoricalTradeGoodDefinition tg) => _tradeGoods.TryGetValue(id, out tg);
        public bool TryGetActor(string id, out HistoricalActorDefinition actor) => _actors.TryGetValue(id, out actor);
        public bool TryGetEvent(string id, out HistoricalEventDefinition evt) => _events.TryGetValue(id, out evt);

        public HistoricalTechnologyDefinition GetTechnology(string id) => _technologies.TryGetValue(id, out var t) ? t : null;
        public HistoricalCropDefinition GetCrop(string id) => _crops.TryGetValue(id, out var c) ? c : null;
        public HistoricalMaterialDefinition GetMaterial(string id) => _materials.TryGetValue(id, out var m) ? m : null;
        public HistoricalWorkshopDefinition GetWorkshop(string id) => _workshops.TryGetValue(id, out var w) ? w : null;
        public HistoricalInstitutionDefinition GetInstitution(string id) => _institutions.TryGetValue(id, out var i) ? i : null;
        public HistoricalMilitaryUnitDefinition GetMilitaryUnit(string id) => _militaryUnits.TryGetValue(id, out var u) ? u : null;
        public HistoricalBuildingDefinition GetBuilding(string id) => _buildings.TryGetValue(id, out var b) ? b : null;
        public HistoricalMonumentDefinition GetMonument(string id) => _monuments.TryGetValue(id, out var mon) ? mon : null;
        public HistoricalTradeGoodDefinition GetTradeGood(string id) => _tradeGoods.TryGetValue(id, out var tg) ? tg : null;
        public HistoricalActorDefinition GetActor(string id) => _actors.TryGetValue(id, out var a) ? a : null;
        public HistoricalEventDefinition GetEvent(string id) => _events.TryGetValue(id, out var e) ? e : null;

        public void Clear()
        {
            _technologies.Clear();
            _crops.Clear();
            _materials.Clear();
            _workshops.Clear();
            _institutions.Clear();
            _militaryUnits.Clear();
            _buildings.Clear();
            _monuments.Clear();
            _tradeGoods.Clear();
            _actors.Clear();
            _events.Clear();
        }

        public static ContentRegistry CreateWithDefaults()
        {
            var reg = new ContentRegistry();
            BronzeAgeNileContentData.Populate(reg);
            WorldExpansionContentData.Populate(reg);
            return reg;
        }
    }
}
