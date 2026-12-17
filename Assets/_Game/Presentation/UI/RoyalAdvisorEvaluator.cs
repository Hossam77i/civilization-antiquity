using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Presentation.Selection;
using Game.Presentation.World;
using Game.Simulation.Crafts;
using Game.Simulation.Engines;
using Game.Simulation.Governance;
using Game.Simulation.Progression;
using Game.Simulation.World;

namespace Game.Presentation.UI
{
    public enum AdvisorDomainTarget : byte
    {
        Farmland = 0,
        Construction = 1,
        RealmCourt = 2,
        RealmPeople = 3,
        RealmScribes = 4,
        Military = 5,
        CommerceTrade = 6,
        CommerceDiplo = 7,
        Chronicle = 8
    }

    public sealed class AdvisorBriefing
    {
        public string DedupKey = string.Empty;
        public byte SeverityLevel; // 0 = Opportunity/Milestone, 1 = Watch, 2 = Urgent/Crisis
        public string TitleKey = string.Empty;
        public string TitleFallback = string.Empty;
        public string WhatHappened = string.Empty;
        public string WhyItMatters = string.Empty;
        public string WhatPlayerCanDo = string.Empty;
        public string WhereLocated = string.Empty;
        public AdvisorDomainTarget Domain = AdvisorDomainTarget.Farmland;
        public SelectionEntityType EntityType = SelectionEntityType.None;
        public uint TargetEntityId;
        public uint TargetSettlementId = 1;
    }

    /// <summary>
    /// Live prioritized Royal Advisor evaluator inspecting SimulationWorld, EmergentSituations,
    /// Decisions, Parcels, Formations, Diplomacy, and Campaign Objectives.
    /// Explains What / Why / Action / Location cleanly and never mutates simulation state.
    /// </summary>
    public static class RoyalAdvisorEvaluator
    {
        public static void CollectBriefings(
            SimulationWorld world,
            CivilizationPresentationRoot presentation,
            List<AdvisorBriefing> output,
            bool isRtl)
        {
            output.Clear();
            if (world == null || presentation == null) return;

            var polity = world.GetPolity(presentation.PlayerKingdomId);
            if (polity == null) return;
            var progEarly = world.Progression;
            bool isEarlyVillage = progEarly != null && progEarly.IsGuidedChronicle && progEarly.CurrentChapterIndex <= 2;

            // 1. Urgent Pending Decisions / Events
            var decisions = presentation.Campaign?.Decisions;
            if (decisions != null && decisions.UnresolvedCount > 0)
            {
                for (int i = 0; i < decisions.PendingDecisions.Count; i++)
                {
                    var d = decisions.PendingDecisions[i];
                    if (d != null && !d.IsResolved)
                    {
                        output.Add(new AdvisorBriefing
                        {
                            DedupKey = $"dec_{d.DecisionId}",
                            SeverityLevel = 2,
                            TitleKey = "ui.adv.pending_dec_title",
                            TitleFallback = "Royal Petition Awaiting Seal",
                            WhatHappened = isRtl ? "وصلت رسالة عاجلة إلى الديوان الملكي تتطلب قرارك." : (string.IsNullOrEmpty(d.Title) ? "A court petition awaits your sovereign decision." : d.Title),
                            WhyItMatters = isRtl ? "تأجيل القرار يؤثر على استقرار المملكة ومخزونها." : "Delayed court petitions lower regional response readiness.",
                            WhatPlayerCanDo = isRtl ? "افتح الديوان الملكي لاختيار القرار المناسب." : "Open Royal Court to review choices & preview costs.",
                            WhereLocated = isRtl ? "طيبة — الديوان" : "Thebes — Court",
                            Domain = AdvisorDomainTarget.RealmCourt,
                            EntityType = SelectionEntityType.Settlement,
                            TargetEntityId = 1,
                            TargetSettlementId = 1
                        });
                        break;
                    }
                }
            }

            // 2. Active Emergent Situations (Famine, Epidemic, Military, Fiscal, Corruption, Infrastructure)
            var situations = presentation.Situations?.ActiveSituations;
            if (situations != null)
            {
                for (int i = 0; i < situations.Count; i++)
                {
                    var sit = situations[i];
                    if (sit == null || sit.IsResolved) continue;
                    byte sev = sit.Severity >= SituationSeverity.SevereCrisis ? (byte)2 : (byte)1;
                    string city = CityLabel(sit.SettlementId, isRtl);

                    switch (sit.Category)
                    {
                        case SituationCategory.FamineAndSubsistence:
                            output.Add(new AdvisorBriefing
                            {
                                DedupKey = $"sit_fam_{sit.SituationId}",
                                SeverityLevel = 2,
                                TitleKey = "ui.adv.famine_title",
                                TitleFallback = "Crisis: Grain Reserves Depleted",
                                WhatHappened = isRtl ? $"مخزون القمح منخفض بشدة ({polity.GranaryGrainTons:F0} طن)." : $"Royal granaries fell to {polity.GranaryGrainTons:F0}t.",
                                WhyItMatters = isRtl ? "نقص الخبز يهدد السكان بالمجاعة ويفجر الاضطرابات." : "Hunger drives peasant unrest and shrinks city workforce.",
                                WhatPlayerCanDo = isRtl ? "أفرج عن 50 طناً للإغاثة أو ازرع أحواضاً جديدة." : "Release 50t grain relief or irrigate & sow parcels.",
                                WhereLocated = city,
                                Domain = AdvisorDomainTarget.Farmland,
                                EntityType = SelectionEntityType.Settlement,
                                TargetEntityId = sit.SettlementId > 0 ? sit.SettlementId : 1,
                                TargetSettlementId = sit.SettlementId > 0 ? sit.SettlementId : 1
                            });
                            break;

                        case SituationCategory.MilitaryInsecurity:
                            output.Add(new AdvisorBriefing
                            {
                                DedupKey = $"sit_mil_{sit.SituationId}",
                                SeverityLevel = sev,
                                TitleKey = "ui.adv.mil_threat_title",
                                TitleFallback = "Frontier Border Vulnerability",
                                WhatHappened = isRtl ? "الحصون الحدودية تفتقر إلى الجاهزية العسكرية الكاملة." : "Border garrisons report thin shield-wall patrols.",
                                WhyItMatters = isRtl ? "ضعف الحدود يعرّض القوافل وسكان الدلتا للغارات." : "Unprotected borders expose caravans and provinces to raids.",
                                WhatPlayerCanDo = isRtl ? "جنّد رماحة إضافيين وابدأ تدريب الفوج." : "Recruit Spearmen (+25) or Fortify frontier camp.",
                                WhereLocated = city,
                                Domain = AdvisorDomainTarget.Military,
                                EntityType = SelectionEntityType.MilitaryFormation,
                                TargetEntityId = 1,
                                TargetSettlementId = sit.SettlementId > 0 ? sit.SettlementId : 1
                            });
                            break;

                        case SituationCategory.InfrastructureDecay:
                            output.Add(new AdvisorBriefing
                            {
                                DedupKey = $"sit_inf_{sit.SituationId}",
                                SeverityLevel = sev,
                                TitleKey = "ui.adv.infra_title",
                                TitleFallback = "Sluice & Canal Maintenance Needed",
                                WhatHappened = isRtl ? "تراجع تدفق القنوات يقلل رطوبة الحقول الزراعية." : "Silted feeder canals restrict Nile basin water flow.",
                                WhyItMatters = isRtl ? "الجفاف يخفض خصوبة المحاصيل وتوريد الصوامع." : "Dry alluvial basins produce half normal grain yields.",
                                WhatPlayerCanDo = isRtl ? "افتح القناطر أو وسّع الصومعة الملكية." : "Open Basin Sluices in Farmland or expand Granary.",
                                WhereLocated = city,
                                Domain = AdvisorDomainTarget.Farmland,
                                EntityType = SelectionEntityType.AgriculturalRegion,
                                TargetEntityId = 1,
                                TargetSettlementId = 1
                            });
                            break;

                        case SituationCategory.FactionalDiscord:
                        case SituationCategory.EpidemicAndSanitation:
                            output.Add(new AdvisorBriefing
                            {
                                DedupKey = $"sit_pop_{sit.SituationId}",
                                SeverityLevel = sev,
                                TitleKey = "ui.adv.unrest_title",
                                TitleFallback = "Domestic Unrest & Civic Pressure",
                                WhatHappened = isRtl ? "تزايد التذمر بين الحرفيين والفلاحين في المدينة." : $"Civic discontent climbed to {polity.PublicDiscontent * 100f:F0}%.",
                                WhyItMatters = isRtl ? "تراجع الرضا يضعف الشرعية الملكية وإنتاج الورش." : "High unrest lowers tax intake and royal authority.",
                                WhatPlayerCanDo = isRtl ? "خفّض الضرائب أو سنّ إصلاحاً إدارياً." : "Lower tax to 6%, release relief, or enact reform.",
                                WhereLocated = city,
                                Domain = AdvisorDomainTarget.RealmCourt,
                                EntityType = SelectionEntityType.Settlement,
                                TargetEntityId = sit.SettlementId > 0 ? sit.SettlementId : 1,
                                TargetSettlementId = sit.SettlementId > 0 ? sit.SettlementId : 1
                            });
                            break;
                    }
                }
            }

            // 3. Direct Quantitative Checks: Food Shortage / Low Granary
            if (polity.GranaryGrainTons < 150f)
            {
                output.Add(new AdvisorBriefing
                {
                    DedupKey = polity.GranaryGrainTons < 60f ? "food_crit" : "food_low",
                    SeverityLevel = polity.GranaryGrainTons < 60f ? (byte)2 : (byte)1,
                    TitleKey = "ui.adv.food_low_title",
                    TitleFallback = "Food Reserve Warning",
                    WhatHappened = isRtl ? $"انخفض مخزون الصومعة الملكية إلى {polity.GranaryGrainTons:F0} طن." : $"Kingdom granary reserve holds only {polity.GranaryGrainTons:F0}t grain.",
                    WhyItMatters = isRtl ? "المخزون المنخفض لا يكفي لموسم الجفاف أو القوافل." : "Thin reserves risk famine if harvest delays occur.",
                    WhatPlayerCanDo = isRtl ? "ازرع قمح الإيمر أو الشعير وافتح القناطر." : "Sow Emmer Wheat/Barley & open irrigation sluices.",
                    WhereLocated = isRtl ? "حقول الضفة الغربية — طيبة" : "Thebes West Bank Fields",
                    Domain = AdvisorDomainTarget.Farmland,
                    EntityType = SelectionEntityType.AgriculturalRegion,
                    TargetEntityId = 1,
                    TargetSettlementId = 1
                });
            }

            // 4. Uncultivated Fallow Basins Check
            if (world.Parcels != null)
            {
                int fallowCount = 0;
                uint firstFallowId = 0;
                uint firstDryId = 0;
                for (int i = 0; i < world.Parcels.Count; i++)
                {
                    var p = world.Parcels[i];
                    if (p.GrowthStage == CropGrowthStage.Fallow || p.GrowthStage == CropGrowthStage.Harvested)
                    {
                        fallowCount++;
                        if (firstFallowId == 0) firstFallowId = p.ParcelId;
                    }
                    if (p.NormalizedMoisture < 0.35f && firstDryId == 0)
                    {
                        firstDryId = p.ParcelId;
                    }
                }

                if (fallowCount > 0)
                {
                    output.Add(new AdvisorBriefing
                    {
                        DedupKey = $"fallow_{fallowCount}",
                        SeverityLevel = 1,
                        TitleKey = "ui.advisor.farmland_title",
                        TitleFallback = "Uncultivated Nile Basin Plots",
                        WhatHappened = isRtl ? $"يوجد {fallowCount} أحواض زراعية بور بانتظار البذار." : $"{fallowCount} alluvial basin parcel(s) lie fallow without crops.",
                        WhyItMatters = isRtl ? "الحقول البور لا تنتج غلالاً لتموين السكان والقوافل." : "Idle parcels waste fertile Nile silt and shrink next harvest.",
                        WhatPlayerCanDo = isRtl ? "ازرع قمح الإيمر أو الشعير الآن بأمر ملكي مجاني." : "Inspect parcel & issue royal edict to Sow Wheat or Barley.",
                        WhereLocated = isRtl ? $"الحقل النيلي #{firstFallowId}" : $"Nile Parcel #{firstFallowId}",
                        Domain = AdvisorDomainTarget.Farmland,
                        EntityType = SelectionEntityType.AgriculturalRegion,
                        TargetEntityId = firstFallowId,
                        TargetSettlementId = 1
                    });
                }

                bool irrigAllowed = progEarly == null || !progEarly.IsGuidedChronicle || progEarly.IsFeatureUnlocked(FeatureUnlockId.IrrigationControls);
                if (firstDryId > 0 && polity.TreasurySilverDeben >= 120f && irrigAllowed)
                {
                    output.Add(new AdvisorBriefing
                    {
                        DedupKey = $"dry_parcel_{firstDryId}",
                        SeverityLevel = 1,
                        TitleKey = "ui.adv.dry_title",
                        TitleFallback = "Low Soil Moisture in Basin",
                        WhatHappened = isRtl ? $"رطوبة الحقل #{firstDryId} أقل من الحد المثالي للنمو." : $"Basin Parcel #{firstDryId} moisture fell below 35%.",
                        WhyItMatters = isRtl ? "التربة الجافة تبطئ الإنبات وترفع الملوحة." : "Dry silt slows germination and increases salt buildup.",
                        WhatPlayerCanDo = isRtl ? "وجّه عمال الشادوف لفتح قنوات الري (120 دبن)." : "Open Shaduf & Feeder Canal (120 Deben).",
                        WhereLocated = isRtl ? $"الحقل النيلي #{firstDryId}" : $"Nile Parcel #{firstDryId}",
                        Domain = AdvisorDomainTarget.Farmland,
                        EntityType = SelectionEntityType.AgriculturalRegion,
                        TargetEntityId = firstDryId,
                        TargetSettlementId = 1
                    });
                }
            }

            // 5. Scribal School / Research Milestone
            bool hasSchool = false;
            if (world.Institutions != null)
            {
                for (int i = 0; i < world.Institutions.Count; i++)
                {
                    var inst = world.Institutions[i];
                    if (inst != null && inst.KingdomId == presentation.PlayerKingdomId &&
                        inst.Category == Game.Simulation.Government.InstitutionCategory.ScribalChanceryAndArchives)
                    {
                        hasSchool = true;
                        break;
                    }
                }
            }
            if (!hasSchool && polity.TreasurySilverDeben >= 120f)
            {
                output.Add(new AdvisorBriefing
                {
                    DedupKey = "milestone_school",
                    SeverityLevel = 0,
                    TitleKey = "ui.advisor.pop_title",
                    TitleFallback = "Opportunity: Charter House of Life",
                    WhatHappened = isRtl ? "الخزانة متخمة بالفضة ويمكن تأسيس مدرسة الكتبة." : "Thebes treasury holds silver ready for a Scribal Academy.",
                    WhyItMatters = isRtl ? "تأسيس بيت الحياة يسرّع البحوث ويرفع كفاءة الجباية." : "House of Life scribes boost research & state efficiency.",
                    WhatPlayerCanDo = isRtl ? "أسس مدرسة بيت الحياة للكتبة (120 دبن)." : "Charter House of Life Scribal School (120 Deben).",
                    WhereLocated = isRtl ? "طيبة — حي الكتبة" : "Thebes — Temple Chancery",
                    Domain = AdvisorDomainTarget.RealmScribes,
                    EntityType = SelectionEntityType.Settlement,
                    TargetEntityId = 1,
                    TargetSettlementId = 1
                });
            }

            // 6. Trade Opportunity (Byblos Cedar or Sinai Copper)
            if (polity.GranaryGrainTons >= 220f)
            {
                output.Add(new AdvisorBriefing
                {
                    DedupKey = "trade_byblos_opp",
                    SeverityLevel = 0,
                    TitleKey = "ui.advisor.trade_title",
                    TitleFallback = "Trade Opportunity: Byblos Cedar Fleet",
                    WhatHappened = isRtl ? $"فائض الحبوب ({polity.GranaryGrainTons:F0} طن) يكفي لتجهيز أسطول جبيل." : $"Surplus grain ({polity.GranaryGrainTons:F0}t) can fund a Byblos voyage.",
                    WhyItMatters = isRtl ? "تصدير 220 طن قمح يجلب 540 دبن فضة وأخشاب أرز." : "Exporting 220t wheat earns +540 Deben & cedar timber.",
                    WhatPlayerCanDo = isRtl ? "أرسل الأسطول التجاري إلى جبيل عبر قائمة التجارة." : "Dispatch Byblos Cedar Fleet in Commerce.",
                    WhereLocated = isRtl ? "جبيل — ساحل الشام" : "Byblos Coastal Port",
                    Domain = AdvisorDomainTarget.CommerceTrade,
                    EntityType = SelectionEntityType.Settlement,
                    TargetEntityId = 3,
                    TargetSettlementId = 3
                });
            }
            else if (polity.GranaryGrainTons >= 80f)
            {
                output.Add(new AdvisorBriefing
                {
                    DedupKey = "trade_sinai_opp",
                    SeverityLevel = 0,
                    TitleKey = "ui.adv.sinai_opp",
                    TitleFallback = "Opportunity: Sinai Copper Caravan",
                    WhatHappened = isRtl ? "يتوفر فائض 80 طن حبوب لقافلة مناجم سيناء." : "80t surplus grain is available for Timna miners.",
                    WhyItMatters = isRtl ? "تجارة النحاس تضيف 280 دبن فضة وتدعم صناعة البرونز." : "Provisioning Timna earns +280 Deben & copper ore.",
                    WhatPlayerCanDo = isRtl ? "أرسل قافلة نحاس سيناء (+280 دبن)." : "Send Sinai Copper Caravan (+280 Deben).",
                    WhereLocated = isRtl ? "تمنع — سيناء" : "Timna Copper Basin",
                    Domain = AdvisorDomainTarget.CommerceTrade,
                    EntityType = SelectionEntityType.Settlement,
                    TargetEntityId = 4,
                    TargetSettlementId = 4
                });
            }

            // 7. Military Readiness Check (scoped strictly to player's kingdom formations)
            if (world.Formations != null && world.Formations.Count > 0)
            {
                Game.Simulation.Military.MilitaryFormation f = null;
                for (int fi = 0; fi < world.Formations.Count; fi++)
                {
                    var cand = world.Formations[fi];
                    if (cand != null && cand.KingdomId == presentation.PlayerKingdomId)
                    {
                        f = cand;
                        break;
                    }
                }
                if (f != null && (f.TrainingReadiness < 0.70f || f.TotalHeadcount < 200))
                {
                    output.Add(new AdvisorBriefing
                    {
                        DedupKey = f.TotalHeadcount < 200 ? "mil_low_troops" : "mil_low_drill",
                        SeverityLevel = 1,
                        TitleKey = "ui.adv.mil_ready_title",
                        TitleFallback = "Regimental Drill & Levy Notice",
                        WhatHappened = isRtl ? $"جاهزية الفوج {f.TrainingReadiness * 100f:F0}% ({f.TotalHeadcount} جندياً)." : $"{f.Name} stands at {f.TrainingReadiness * 100f:F0}% readiness ({f.TotalHeadcount} troops).",
                        WhyItMatters = isRtl ? "رفع التدريب والقوام يردع الغارات ويعزز الأمن." : "Drilled bronze formations raise deterrence and stability.",
                        WhatPlayerCanDo = isRtl ? "أصدر أمر تدريب 14 يوماً أو تجنيد 25 رماحاً." : "Order 14-Day Shield & Spear Drill or Enlist +25.",
                        WhereLocated = isRtl ? "معسكر الحرس الملكي — طيبة" : "Thebes Medjay Garrison",
                        Domain = AdvisorDomainTarget.Military,
                        EntityType = SelectionEntityType.MilitaryFormation,
                        TargetEntityId = f.FormationId,
                        TargetSettlementId = f.SettlementId
                    });
                }
            }

            // 8. Production Bottlenecks & Flood Crest Watch
            for (int w = 0; w < world.Workshops.Count; w++)
            {
                var ws = world.Workshops[w];
                if (ws.KingdomId != presentation.PlayerKingdomId) continue;
                if (ws.OperationalStatus != WorkshopOperationalStatus.Operating)
                {
                    string wsNameAr = LocalizeWorkshopNameAr(ws.Name);
                    string wsReasonAr = LocalizeBlockedReasonAr(ws.BlockedReason);
                    output.Add(new AdvisorBriefing
                    {
                        DedupKey = $"ws_block_{ws.WorkshopId}_{ws.OperationalStatus}",
                        SeverityLevel = 1,
                        TitleKey = "ui.adv.bottleneck_title",
                        TitleFallback = "Workshop Supply Bottleneck",
                        WhatHappened = isRtl
                            ? $"توقفت الورشة «{wsNameAr}» بسبب: {wsReasonAr}."
                            : $"{ws.Name} stalled ({ws.BlockedReason}).",
                        WhyItMatters = isRtl
                            ? "توقف الإنتاج يقلل السلع المصنعة والأدوات وعوائد التجارة."
                            : "Halted workshops choke tools, linen, bread, and export stocks.",
                        WhatPlayerCanDo = isRtl
                            ? "افتح الشعب والورش لإعادة توزيع العمال أو شحن المواد."
                            : "Open Realm -> People to shift labor or supply raw goods.",
                        WhereLocated = CityLabel(ws.SettlementId, isRtl, isEarlyVillage),
                        Domain = AdvisorDomainTarget.RealmPeople,
                        EntityType = SelectionEntityType.Building,
                        TargetEntityId = ws.SettlementId * 100u + 3u,
                        TargetSettlementId = ws.SettlementId
                    });
                    break;
                }
            }

            if (world.Hydrology != null && world.Hydrology.CurrentFloodSeverity != NileFloodSeverity.OptimalInundation)
            {
                bool isLow = world.Hydrology.CurrentFloodSeverity == NileFloodSeverity.LowDrought;
                output.Add(new AdvisorBriefing
                {
                    DedupKey = $"flood_{world.Hydrology.CurrentFloodSeverity}",
                    SeverityLevel = isLow ? (byte)2 : (byte)1,
                    TitleKey = isLow ? "ui.adv.low_flood" : "ui.adv.high_flood",
                    TitleFallback = isLow ? "Warning: Shallow Nile Flood" : "High Nile Crest Alert",
                    WhatHappened = isRtl
                        ? $"سجل مقياس النيل منسوب {world.Hydrology.CurrentFloodLevelMeters:F1}م."
                        : $"Elephantine Nilometer reads {world.Hydrology.CurrentFloodLevelMeters:F1}m flood crest.",
                    WhyItMatters = isRtl
                        ? "تذبذب الفيضان يؤثر مباشرة على خصوبة التربة والمحصول."
                        : "Abnormal flood crests alter soil recharge and grain harvests.",
                    WhatPlayerCanDo = isRtl
                        ? "وسّع قنوات الري واحتفظ باحتياطي الصومعة."
                        : "Inspect basin parcels, open sluices, and safeguard reserves.",
                    WhereLocated = isRtl ? "وادي النيل — مقياس الفيضان" : "Nile Nilometer Basin",
                    Domain = AdvisorDomainTarget.Farmland,
                    EntityType = SelectionEntityType.AgriculturalRegion,
                    TargetEntityId = 1,
                    TargetSettlementId = 1
                });
            }

            // 9. Production / Construction Surplus Opportunity
            if (polity.TreasurySilverDeben >= 250f)
            {
                output.Add(new AdvisorBriefing
                {
                    DedupKey = "prod_surplus_build",
                    SeverityLevel = 0,
                    TitleKey = "ui.advisor.construct_title",
                    TitleFallback = "Treasury Surplus for Civic Works",
                    WhatHappened = isRtl ? $"تملك الخزانة {polity.TreasurySilverDeben:F0} دبن متاحة للبناء الملكي." : $"Treasury holds {polity.TreasurySilverDeben:F0} Deben for civic investment.",
                    WhyItMatters = isRtl ? "تشغيل المصاهر والصوامع والمعابد يرسّخ اقتصاد المملكة." : "Foundries boost bronze gear; granaries widen famine buffers.",
                    WhatPlayerCanDo = isRtl ? "تفقّد مشاريع البناء: الصومعة، المسبك، أو المعبد." : "Commission Municipal Granary, Foundry, or Sanctuary.",
                    WhereLocated = isRtl ? "طيبة — حي الورش والعمارة" : "Thebes Construction Quarter",
                    Domain = AdvisorDomainTarget.Construction,
                    EntityType = SelectionEntityType.Settlement,
                    TargetEntityId = 1,
                    TargetSettlementId = 1
                });
            }

            // 9. Diplomacy Opportunity
            var relByblos = world.Diplomacy?.FindRelationship(presentation.PlayerKingdomId, 3);
            if (relByblos != null && relByblos.Trust < 0.72f)
            {
                output.Add(new AdvisorBriefing
                {
                    DedupKey = "diplo_byblos_pact",
                    SeverityLevel = 0,
                    TitleKey = "ui.adv.diplo_opp",
                    TitleFallback = "Diplomacy: Strengthen Levant Accord",
                    WhatHappened = isRtl ? $"الثقة المتبادلة مع جبيل عند {relByblos.Trust * 100f:F0}%." : $"Diplomatic trust with Byblos sits at {relByblos.Trust * 100f:F0}%.",
                    WhyItMatters = isRtl ? "المعاهدات الثنائية تؤمّن تجارة أخشاب الأرز وتمنع التوتر." : "Signed pacts secure Levant timber lanes and court prestige.",
                    WhatPlayerCanDo = isRtl ? "اقترح ميثاقاً تجارياً أو أرسل هدية ملكية." : "Propose Trade Pact or Send Diplomatic Gift.",
                    WhereLocated = isRtl ? "جبيل — الدبلوماسية الخارجية" : "Byblos Foreign Court",
                    Domain = AdvisorDomainTarget.CommerceDiplo,
                    EntityType = SelectionEntityType.Settlement,
                    TargetEntityId = 3,
                    TargetSettlementId = 3
                });
            }

            // 10. Settlement Evolution & Social Needs Briefing
            var capMuni = world.Municipalities?.GetMunicipality(1);
            var capSett = world.GetSettlement(1);
            if (capMuni != null && capSett?.Workforce != null && capSett.Workforce.OverallNeedSatisfaction01 < 0.78f)
            {
                string needAr = LocalizeNeedTokenAr(capSett.Workforce.PrimaryUnmetNeedToken);
                output.Add(new AdvisorBriefing
                {
                    DedupKey = $"needs_{capSett.Workforce.PrimaryUnmetNeedToken}",
                    SeverityLevel = 1,
                    TitleKey = "ui.adv.needs_gap",
                    TitleFallback = "Household Needs Require Attention",
                    WhatHappened = isRtl
                        ? $"تراجع رضا سكان طيبة إلى {capSett.Workforce.OverallNeedSatisfaction01 * 100f:F0}% (العجز الأساسي: {needAr})."
                        : $"Theban household satisfaction is {capSett.Workforce.OverallNeedSatisfaction01 * 100f:F0}% (Primary need: {capSett.Workforce.PrimaryUnmetNeedToken}).",
                    WhyItMatters = isRtl
                        ? "نقص المساكن أو الكتان أو الفخار أو الأدوات يرفع السخط الشعبي."
                        : "Deficits in housing, linen, pottery, or bronze tools feed social discontent.",
                    WhatPlayerCanDo = isRtl
                        ? "افتح الشعب والحاجات أو قم برعاية احتفال ديني."
                        : "Inspect Realm -> People for household gaps or build districts/workshops.",
                    WhereLocated = CityLabel(1, isRtl, isEarlyVillage),
                    Domain = AdvisorDomainTarget.RealmPeople,
                    EntityType = SelectionEntityType.Settlement,
                    TargetEntityId = 1,
                    TargetSettlementId = 1
                });
            }
            else if (capMuni != null && capMuni.NextTierBlocker != "MaxTierReached" && capMuni.NextTierBlocker != "ReadyToEvolve")
            {
                string tierAr = LocalizeDevelopmentTierAr(capMuni.DevelopmentTier);
                string blockerAr = LocalizeTierBlockerAr(capMuni.NextTierBlocker);
                output.Add(new AdvisorBriefing
                {
                    DedupKey = $"evol_{capMuni.NextTierBlocker}",
                    SeverityLevel = 0,
                    TitleKey = "ui.adv.settlement_evol",
                    TitleFallback = "Urban Evolution Milestone",
                    WhatHappened = isRtl
                        ? $"طيبة عند مرحلة {tierAr} (التقدم {capMuni.DevelopmentScore01 * 100f:F0}%، العائق: {blockerAr})."
                        : $"Thebes sits at {capMuni.DevelopmentTier} ({capMuni.DevelopmentScore01 * 100f:F0}%; limiter: {capMuni.NextTierBlocker}).",
                    WhyItMatters = isRtl
                        ? "الارتقاء العمراني يفتح أحياءً جديدة ويزيد القدرة الاستيعابية وهيبة العاصمة."
                        : "Advancing urban tiers expands organic quarters, trade draw, and prestige.",
                    WhatPlayerCanDo = isRtl
                        ? "تفقّد بطاقة تطور المدينة لمعالجة العنصر الأضعف."
                        : "Open City Evolution card in Settlement inspector to clear the blocker.",
                    WhereLocated = CityLabel(1, isRtl, isEarlyVillage),
                    Domain = AdvisorDomainTarget.Construction,
                    EntityType = SelectionEntityType.Settlement,
                    TargetEntityId = 1,
                    TargetSettlementId = 1
                });
            }

            // 11. Idle Technology Research Opportunity
            bool anyResearchActive = false;
            for (int r = 0; r < world.ResearchProjects.Count; r++)
            {
                if (!world.ResearchProjects[r].IsCompleted) { anyResearchActive = true; break; }
            }
            if (!anyResearchActive && world.Technologies.Count > 0)
            {
                output.Add(new AdvisorBriefing
                {
                    DedupKey = "idle_tech_tree",
                    SeverityLevel = 0,
                    TitleKey = "ui.adv.tech_idle",
                    TitleFallback = "House of Life Awaits Decree",
                    WhatHappened = isRtl
                        ? "كتبة بيت الحياة مستعدون لبدء بحث تقني جديد."
                        : "Royal scribes await your commission for the next Bronze Age technology.",
                    WhyItMatters = isRtl
                        ? "التقنيات تعزز الحصاد والورش وسرعة السفن والمشاريع الحجرية."
                        : "Completed technologies permanently boost harvests, crafts, ships, and masonry.",
                    WhatPlayerCanDo = isRtl
                        ? "افتح الكتبة والتقنية لاختيار تقنية متاحة للبحث."
                        : "Open Realm -> Scribes to commission an available technology.",
                    WhereLocated = isRtl ? "طيبة — بيت الحياة" : "Thebes — House of Life",
                    Domain = AdvisorDomainTarget.RealmScribes,
                    EntityType = SelectionEntityType.Settlement,
                    TargetEntityId = 1,
                    TargetSettlementId = 1
                });
            }

            // 12. Economic Assistance & Guided Feature Discovery Filter
            var prog = world.Progression;
            if (prog != null)
            {
                if (prog.HealthSnapshot.HealthLevel >= EconomicHealthLevel.Level2_GuidedRecovery)
                {
                    output.Add(new AdvisorBriefing
                    {
                        DedupKey = $"relief_lvl_{(byte)prog.HealthSnapshot.HealthLevel}",
                        SeverityLevel = 2,
                        TitleKey = "ui.adv.royal_relief_title",
                        TitleFallback = "Royal Emergency Relief Available",
                        WhatHappened = isRtl
                            ? $"مؤشر الاقتصاد في مستوى حرج ({prog.HealthSnapshot.GranaryTons:F0} طن قمح، {prog.HealthSnapshot.TreasuryDeben:F0} دبن)."
                            : $"Settlement economy under acute stress ({prog.HealthSnapshot.GranaryTons:F0}t grain, {prog.HealthSnapshot.TreasuryDeben:F0} Deben).",
                        WhyItMatters = isRtl
                            ? "استدعاء قافلة الإغاثة الملكية يمنح غلالاً وتمويلاً عاجلاً لمنع انهيار القرية."
                            : "Summoning Royal Relief delivers bounded grain, silver, and supplies to avoid collapse.",
                        WhatPlayerCanDo = isRtl
                            ? "افتح السجل الملكي واطلب الإغاثة الملكية العاجلة."
                            : "Open Chronicle to request Royal Relief or complete active recovery task.",
                        WhereLocated = CityLabel(1, isRtl),
                        Domain = AdvisorDomainTarget.Chronicle,
                        EntityType = SelectionEntityType.Settlement,
                        TargetEntityId = 1,
                        TargetSettlementId = 1
                    });
                }

                if (prog.IsGuidedChronicle)
                {
                    for (int i = output.Count - 1; i >= 0; i--)
                    {
                        var b = output[i];
                        bool allowed = b.Domain switch
                        {
                            AdvisorDomainTarget.Farmland => prog.IsFeatureUnlocked(FeatureUnlockId.FarmlandPanel),
                            AdvisorDomainTarget.Construction => prog.IsFeatureUnlocked(FeatureUnlockId.ConstructionPanel),
                            AdvisorDomainTarget.RealmPeople => prog.IsFeatureUnlocked(FeatureUnlockId.WorkforceAndHousing),
                            AdvisorDomainTarget.RealmCourt => prog.IsFeatureUnlocked(FeatureUnlockId.GovernanceAndTaxation),
                            AdvisorDomainTarget.RealmScribes => prog.IsFeatureUnlocked(FeatureUnlockId.EducationAndResearch),
                            AdvisorDomainTarget.CommerceTrade => prog.IsFeatureUnlocked(FeatureUnlockId.TradeAndMarkets),
                            AdvisorDomainTarget.CommerceDiplo => prog.IsFeatureUnlocked(FeatureUnlockId.DiplomacyAndEnvoys),
                            AdvisorDomainTarget.Military => prog.IsFeatureUnlocked(FeatureUnlockId.MilitaryDefense),
                            _ => true
                        };
                        if (allowed && b.DedupKey != null)
                        {
                            if (b.DedupKey.StartsWith("dry_parcel_") && !prog.IsFeatureUnlocked(FeatureUnlockId.IrrigationControls))
                                allowed = false;
                            else if (b.DedupKey.StartsWith("sit_inf_") &&
                                     !prog.IsFeatureUnlocked(FeatureUnlockId.IrrigationControls) &&
                                     !prog.IsFeatureUnlocked(FeatureUnlockId.ConstructionPanel))
                                allowed = false;
                        }
                        if (!allowed) output.RemoveAt(i);
                    }
                }
            }

            // Sort strictly: Crisis/Urgent (2) first, then Watch (1), then Opportunities (0)
            output.Sort((a, b) => b.SeverityLevel.CompareTo(a.SeverityLevel));
        }

        private static string CityLabel(uint settlementId, bool isRtl, bool isEarlyVillage = false) => settlementId switch
        {
            2 => isRtl ? "بر رمسيس (الدلتا)" : "Per-Ramses (Delta)",
            3 => isRtl ? "جبيل (ساحل الأرز)" : "Byblos (Coast)",
            4 => isRtl ? "تمنع (مناجم سيناء)" : "Timna (Sinai)",
            _ => isEarlyVillage
                ? (isRtl ? "واسط (قرية النيل)" : "Waset (Nile Village)")
                : (isRtl ? "طيبة (العاصمة)" : "Thebes (Capital)")
        };

        private static string LocalizeWorkshopNameAr(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "الورشة الملكية";
            if (raw.IndexOf("Copper", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("Bronze", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("Foundry", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return "مسبك النحاس والأدوات";
            if (raw.IndexOf("Mill", System.StringComparison.OrdinalIgnoreCase) >= 0) return "مطحنة الغلال النيلية";
            if (raw.IndexOf("Bak", System.StringComparison.OrdinalIgnoreCase) >= 0) return "مخبز القمح الملكي";
            if (raw.IndexOf("Loom", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("Linen", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("Weaver", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return "منسج الكتان الملكي";
            if (raw.IndexOf("Pottery", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("Kiln", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return "فرن الفخار والخزف";
            if (raw.IndexOf("Joiner", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("Timber", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("Carpent", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return "ورشة نجارة الأرز";
            if (raw.IndexOf("Papyrus", System.StringComparison.OrdinalIgnoreCase) >= 0) return "ورشة ورق البردي";
            return "الورشة الحرفية";
        }

        private static string LocalizeBlockedReasonAr(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "توقف مؤقت";
            if (raw.StartsWith("MissingInput:", System.StringComparison.OrdinalIgnoreCase))
            {
                string comm = raw.Substring("MissingInput:".Length);
                string commAr = comm switch
                {
                    "CopperOre" => "خام النحاس",
                    "CopperIngot" => "سبائك النحاس",
                    "TinOre" => "خام القصدير",
                    "BronzeIngot" => "سبائك البرونز",
                    "GrainEmmerWheat" => "قمح الإيمر",
                    "WheatFlour" => "دقيق القمح",
                    "FlaxFiber" => "ألياف الكتان",
                    "ClayRaw" => "الطين الخام",
                    "CedarTimber" => "خشب الأرز",
                    "LimestoneFlux" => "الحجر الجيري",
                    "PapyrusReed" => "قصب البردي",
                    _ => "مواد خام"
                };
                return $"نقص مادة {commAr}";
            }
            return raw switch
            {
                "MissingWorkers" => "نقص العمال",
                "MissingRawMaterials" => "نقص المواد الخام",
                "StorageFull" => "امتلاء المخازن",
                "InsufficientFunds" => "نقص التمويل",
                "TemporarilyInactive" => "متوقفة مؤقتاً",
                "UnderConstruction" => "تحت الإنشاء",
                _ => "عائق في سلسلة الإمداد"
            };
        }

        private static string LocalizeNeedTokenAr(string token) => token switch
        {
            "Food" or "Grain" or "Bread" => "الغذاء والخبز",
            "Housing" => "المسكن",
            "Clothing" or "Linen" => "الكتان والكساء",
            "HouseholdGoods" or "Pottery" => "الأواني والفخار",
            "Tools" or "BronzeTools" => "الأدوات البرونزية",
            "Culture" or "Temples" => "الطقوس والمعابد",
            "None" or "" or null => "لا يوجد",
            _ => "الاحتياجات الأساسية"
        };

        private static string LocalizeDevelopmentTierAr(Game.Civics.SettlementDevelopmentTier tier) => tier switch
        {
            Game.Civics.SettlementDevelopmentTier.AgriculturalHamlet => "قرية زراعية",
            Game.Civics.SettlementDevelopmentTier.GrowingVillage => "قرية نامية",
            Game.Civics.SettlementDevelopmentTier.EstablishedTown => "بلدة راسخة",
            Game.Civics.SettlementDevelopmentTier.UrbanCenter => "مركز حضري",
            Game.Civics.SettlementDevelopmentTier.AdministrativeCity => "مدينة إدارية",
            Game.Civics.SettlementDevelopmentTier.CeremonialCapital => "عاصمة مقدسة",
            _ => "مستوطنة نيلية"
        };

        private static string LocalizeTierBlockerAr(string blocker) => blocker switch
        {
            "FoodSecurity" => "الأمن الغذائي",
            "WaterAccess" => "المياه والنظافة",
            "HousingCapacity" => "السعة السكنية",
            "TradeOutput" => "الإنتاج والتجارة",
            "Infrastructure" => "البنية التحتية",
            "CulturalPrestige" => "الهيبة الثقافية",
            "Population" => "تعداد السكان",
            "ReadyToEvolve" => "جاهزة للارتقاء",
            "MaxTierReached" => "أعلى مرتبة",
            _ => "متطلبات النمو"
        };
    }
}
