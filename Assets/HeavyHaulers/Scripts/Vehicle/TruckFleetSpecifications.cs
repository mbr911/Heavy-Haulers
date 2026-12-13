using System;
using System.Collections.Generic;

namespace HeavyHaulers.Vehicle
{
    public enum TruckDumpBodyType
    {
        Bucket,
        Box
    }

    public sealed class TruckDumpBodyOption
    {
        public string ConfigurationId { get; }
        public TruckDumpBodyType BodyType { get; }
        public float CapacityCubicMetres { get; }
        public bool ExhaustGasHeated { get; }
        public bool HasTailgate { get; }
        public float? MaximumTippingAngleDegrees { get; }

        public TruckDumpBodyOption(string configurationId, TruckDumpBodyType bodyType,
            float capacityCubicMetres, bool exhaustGasHeated, bool hasTailgate,
            float? maximumTippingAngleDegrees)
        {
            ConfigurationId = configurationId;
            BodyType = bodyType;
            CapacityCubicMetres = capacityCubicMetres;
            ExhaustGasHeated = exhaustGasHeated;
            HasTailgate = hasTailgate;
            MaximumTippingAngleDegrees = maximumTippingAngleDegrees;
        }
    }

    public enum TruckDrivelineFeature
    {
        InterAxleDifferentialLock,
        FrontAxleDifferentialLock,
        MiddleAxleDifferentialLock,
        RearAxleDifferentialLock,
        SelectableFourWheelDrive
    }

    /// <summary>
    /// Source-backed fleet data. Unknown values stay null instead of being replaced
    /// with guessed values or runtime tuning defaults.
    /// </summary>
    public sealed class TruckFleetSpecification
    {
        public string TruckId { get; }
        public string DisplayName { get; }
        public int? TotalAxles { get; }
        public int? DrivenAxles { get; }
        public int? WheelColliderCount { get; }
        public int? DrivenWheelColliderCount { get; }
        public int? SteerableWheelColliderCount { get; }
        public string DriveLayout { get; }
        public float? BodyCapacityCubicMetres { get; }
        public float? RatedPayloadMassKg { get; }
        public float? ReinforcedSuspensionPayloadMassKg { get; }
        public IReadOnlyList<TruckDumpBodyOption> DumpBodyOptions { get; }
        public string Engine { get; }
        public float? EngineDisplacementLitres { get; }
        public float? RatedPowerHp { get; }
        public float? PeakTorqueNm { get; }
        public int? ForwardGears { get; }
        public string Gearbox { get; }
        public float? DifferentialRatio { get; }
        public string RearAxle { get; }
        public int? ClutchDiameterMm { get; }
        public float? FuelTankLitres { get; }
        public float? CompressorFlowLitresPerMinute { get; }
        public float? CompressorRatedRpm { get; }
        public string Brakes { get; }
        public bool BrakeArchitectureConfirmed { get; }
        public bool SpringBrakeOnFrontAxle { get; }
        public string Suspension { get; }
        public string Notes { get; }
        private readonly HashSet<TruckDrivelineFeature> confirmedDrivelineFeatures;
        private readonly HashSet<TruckDrivelineFeature> confirmedSelectableControls;

        /// <summary>Returns true only for driveline hardware documented on this exact variant.</summary>
        public bool HasConfirmedDrivelineFeature(TruckDrivelineFeature feature) =>
            confirmedDrivelineFeatures.Contains(feature);

        /// <summary>
        /// Returns true only when the exact driver's selectable control is documented.
        /// Hardware fitment alone does not prove a cab switch or control method.
        /// </summary>
        public bool HasConfirmedSelectableControl(TruckDrivelineFeature feature) =>
            confirmedSelectableControls.Contains(feature);

        public TruckFleetSpecification(
            string truckId, string displayName, int? totalAxles, int? drivenAxles,
            int? wheelColliderCount, int? drivenWheelColliderCount, int? steerableWheelColliderCount,
            string driveLayout, float? bodyCapacityCubicMetres, string engine,
            float? engineDisplacementLitres, float? ratedPowerHp, float? peakTorqueNm,
            int? forwardGears, string gearbox, float? differentialRatio, string rearAxle,
            int? clutchDiameterMm, float? fuelTankLitres,
            float? compressorFlowLitresPerMinute, float? compressorRatedRpm, string brakes,
            bool brakeArchitectureConfirmed, bool springBrakeOnFrontAxle, string suspension, string notes,
            TruckDrivelineFeature[] confirmedDrivelineFeatures = null,
            TruckDrivelineFeature[] confirmedSelectableControls = null,
            float? ratedPayloadMassKg = null,
            float? reinforcedSuspensionPayloadMassKg = null,
            TruckDumpBodyOption[] dumpBodyOptions = null)
        {
            TruckId = truckId;
            DisplayName = displayName;
            TotalAxles = totalAxles;
            DrivenAxles = drivenAxles;
            WheelColliderCount = wheelColliderCount;
            DrivenWheelColliderCount = drivenWheelColliderCount;
            SteerableWheelColliderCount = steerableWheelColliderCount;
            DriveLayout = driveLayout;
            BodyCapacityCubicMetres = bodyCapacityCubicMetres;
            RatedPayloadMassKg = ratedPayloadMassKg;
            ReinforcedSuspensionPayloadMassKg = reinforcedSuspensionPayloadMassKg;
            DumpBodyOptions = Array.AsReadOnly(dumpBodyOptions ?? Array.Empty<TruckDumpBodyOption>());
            Engine = engine;
            EngineDisplacementLitres = engineDisplacementLitres;
            RatedPowerHp = ratedPowerHp;
            PeakTorqueNm = peakTorqueNm;
            ForwardGears = forwardGears;
            Gearbox = gearbox;
            DifferentialRatio = differentialRatio;
            RearAxle = rearAxle;
            ClutchDiameterMm = clutchDiameterMm;
            FuelTankLitres = fuelTankLitres;
            CompressorFlowLitresPerMinute = compressorFlowLitresPerMinute;
            CompressorRatedRpm = compressorRatedRpm;
            Brakes = brakes;
            BrakeArchitectureConfirmed = brakeArchitectureConfirmed;
            SpringBrakeOnFrontAxle = springBrakeOnFrontAxle;
            Suspension = suspension;
            Notes = notes;
            this.confirmedDrivelineFeatures = new HashSet<TruckDrivelineFeature>(
                confirmedDrivelineFeatures ?? Array.Empty<TruckDrivelineFeature>());
            this.confirmedSelectableControls = new HashSet<TruckDrivelineFeature>(
                confirmedSelectableControls ?? Array.Empty<TruckDrivelineFeature>());
        }
    }

    /// <summary>
    /// Canonical technical reference data for the approved launch fleet.
    /// This catalog is not a physics-tuning preset: unverified values remain unknown.
    /// </summary>
    public static class TruckFleetSpecifications
    {
        private static readonly Dictionary<string, TruckFleetSpecification> ById =
            new Dictionary<string, TruckFleetSpecification>(StringComparer.OrdinalIgnoreCase)
            {
                {
                    "daf-1600-f218",
                    new TruckFleetSpecification(
                        "daf-1600-f218", "DAF 1600 F218", 2, null, 4, null, null, "Not confirmed",
                        6f, "DAF F1600 DF naturally aspirated or DTD turbocharged; exact engine variant not selected",
                        6.17f, null, null, 5, "AK S-35/2 listed in the F1600 DF/DTD instruction book; fifth direct or overdrive; exact F218 installation not confirmed",
                        null, "DAF 1635", null, null, null, null, null, false, false, "Leaf springs",
                        "DAF F1600 DF/DTD factory instruction book (May 1971) specifies 126 DIN hp / 39 mkg for DF and 136 DIN hp / 46 mkg for DTD (SAE figures differ); these variant-specific values are not assigned until the engine is selected. It lists AK S-35/2 with fifth direct or overdrive. The manual lists 310 mm DF or 350 mm DTD clutch, 120 or 200 L fuel tank, 1635 rear axle with 5.14/5.72/6.33 ratios, and 6.5x20 or 7.5x20 rims with 9.00x20 or 10.00x20 14-ply tyres. Three distinct brake architectures are listed (vacuum hydraulic single circuit; air-assisted hydraulic dual circuit; air-operated mechanical dual circuit with rear spring brakes). Exact F218 chassis/build variant remains unidentified; do not turn any of these alternatives into a selected fitment without build evidence.")
                },
                {
                    "man-tgs-8x4-medium-height-tipper",
                    new TruckFleetSpecification(
                        "man-tgs-8x4-medium-height-tipper", "MAN TGS 35.400 8x4 BB CH", 4, 2, 8, 4, 4, "8x4",
                        null, "MAN D1556LF17", 9.037f, 394.5f, 1800f, 12,
                        "MAN TipMatic 12-speed automated manual (default); optional factory-listed 16-speed manual transmission. Exact manual gearbox code on the 2022 build is not named in the public sheet.",
                        3.7f, "Single-reduction rear tandem drive axles; cross-axle and inter-axle differential lock hardware",
                        430, 300f, null, null,
                        "Dual-circuit pneumatic EBS/ABS service brakes with disc foundation brakes; rear spring parking brakes; air dryer",
                        true, false, "Three-leaf parabolic front and rear-bogie springs with dampers and stabilisers",
                        "Selected launch fitment: TGS 35.400 8x4 BB CH, D1556LF17 9.037 L, 400 PS converted to 394.5 mechanical hp, 1,800 Nm peak torque over 1,000-1,500 rpm, TipMatic 12-speed ratios 12.92/9.98/7.67/5.94/4.57/3.53/2.83/2.19/1.68/1.30/1.00/0.77, reverse 12.03 and 9.92, 3.70 final drive, 430 mm clutch, 300 L diesel tank, 32,000 kg UK legal GVW and 35,000 kg design GVW. Factory data confirms four axles, two driven rear axles, two steering front axles, EBS/ABS disc brakes and rear spring parking brakes. The published 9,697 kg kerb mass is recorded in the reference file but payload and dump-body volume are not stated as certified values here. No compressor flow, PTO hydraulic flow/pressure, hub-reduction ratio, or complete engine torque curve is inferred.",
                        new[] { TruckDrivelineFeature.InterAxleDifferentialLock })
                },
                {
                    "toyota-da116-1976",
                    new TruckFleetSpecification(
                        "toyota-da116-1976", "Toyota DA116 (1976)", null, null, null, null, null, "Not confirmed",
                        6f, "Toyota 2D six-cylinder diesel", 6.494f, null, null, 5,
                        "Toyota DA116-H OEM catalogue: 5FD transmission; 5F shift type; exact 1976 chassis suffix still unconfirmed", null, null, null, null,
                        null, null, "Toyota parts catalog lists an AIR BRAKE SYSTEM for DA115/116 variants with 5FD/5FO; exact 1976 chassis code and brake variant remain unconfirmed", false, false, null,
                        "130 PS is associated with the DA115C family and is not confirmed for this exact DA116 model year. A parts catalogue shows air-brake assemblies for some DA115/116 variants, but the exact 1976 chassis/transmission code is needed before selecting the system.")
                },
                {
                    "shacman-f3000",
                    new TruckFleetSpecification(
                        "shacman-f3000", "Shacman F3000", 3, 2, 6, 4, 2, "6x4",
                        16f, "Weichai WP10.380E22", 9.726f, 380f, null, 12,
                        "FAST 12JSD200T-B + QH50 (SX3255DT404 reference build)", 5.262f, "HANDE/MAN; 9.5 t front and 16 t rear axle ratings",
                        430, 400f, null, null, "Dual-circuit air brakes, spring parking brake, exhaust brake", true, false,
                        "Leaf springs",
                        "Manufacturer-listed SX3255DT404 reference uses FAST 12JSD200T-B + QH50, 430 mm diaphragm clutch, 16T rear axle with 5.262 ratio, 850x300 frame, multi-leaf springs, 400 L tank and 12.00R20 tyres. Torque curve and the meaning/details of the QH50 suffix still need the matching component documentation.")
                },
                {
                    "renault-kerax-380-34",
                    new TruckFleetSpecification(
                        "renault-kerax-380-34", "Renault Kerax 380.34", 3, 2, 6, 4, 2, "6x4",
                        16f, "Renault DXi11 family; exact engine rating/build variant not locked", 10.8f, null, null, null,
                        "ZF 16S1830 is listed in a personalized Kerax 380.34 sheet; exact installed gearbox not confirmed", null,
                        "Exact rear axle/tandem build not confirmed",
                        null, null, null, null, "Exact service-brake architecture and calibration not confirmed for the selected completed truck", false, false,
                        null,
                        "The personalized 380.34 sheet is a third-party-hosted copy, not an authenticated factory build record. It reports 374 hp, 1800 Nm, ZF 16S1830, PMR3361 tandem/hub reduction and a 430 mm clutch; these remain research candidates and are deliberately not loaded as confirmed powertrain/brake values. A 2010 road-test gives a coherent 379 hp / 1800 Nm dump-truck example, while Renault's Euro 5 brochure shows a separate 380 hp DXi11 rating. Do not combine these market/year variants. Keep exact torque curve, gearbox, axle, clutch, tank, brakes, suspension, chassis mass and PTO/hydraulics unresolved until a matching build sheet is available.")
                },
                {
                    "hino-700-zs-4041",
                    new TruckFleetSpecification(
                        "hino-700-zs-4041", "Hino 700 ZS 4041", 3, 2, 6, 4, 2, "6x4",
                        18f, "Hino E13C-YR", 12.913f, 404f, 1618f, 16,
                        "ZF 16S1830 (16 forward + 2 reverse)", 5.410f,
                        "Tandem double-drive rear axles with inter-axle diff lock and hub reduction",
                        430, 330f, null, null, "Full-air dual-circuit S-cam drum service brakes; rear spring parking/emergency brakes; ABS and air dryer", true, false,
                        null,
                        "Torque conversion: 165 kgf·m ≈ 1618 Nm. Do not substitute the different 2022 E13C-WH 420 PS variant. The ZS-4041 brake leaflet reviewed lists E13C-TL rather than the project E13C-YR; use it for the chassis brake architecture only until an engine/build-matched Hino sheet is available.",
                        new[] { TruckDrivelineFeature.InterAxleDifferentialLock })
                },
                {
                    "ural-next-55571-5121-74",
                    new TruckFleetSpecification(
                        "ural-next-55571-5121-74", "Ural NEXT 55571-5121-74", 3, 3, 6, 6, 2, "6x6",
                        10f, "YaMZ-53613-10", 6.65f, 310f, 1226f, 9,
                        "Factory-listed gearbox options: ZF 9S1310TO mechanical 9-speed (default launch fitment) or KP-1105 mechanical 5-speed (workshop-selectable alternative)",
                        null, "Three driven axles; drive axle ratio 7.49; inter-axle differential lock; inter-wheel locks on middle and rear axles",
                        null, 480f, null, null,
                        "Pneumatic service brakes with ABS; pneumatic parking-brake control",
                        true, false, "Heavy-duty leaf springs",
                        "The default launch fitment is the factory-listed ZF 9S1310TO mechanical 9-speed option. KP-1105 5-speed is a separate factory-listed alternative that the player can install instead through the Ural workshop gearbox-assembly slot; the two options replace one another and are never combined. The two-speed transfer case has High 1.04 / Low 2.15; the 7.49 value is the drive axle ratio. Factory torque is 125 kgf.m (approximately 1,226 Nm) over 1,300-1,600 rpm; this is not a complete torque curve. The factory platform family includes exhaust-gas-heated bucket and box bodies. The 2016 supplement documents 8 m3 bucket with or without tailgate, 8.5 m3 box, 10 m3 bucket and 11.5 m3 box; for tailgate-equipped bodies it gives 55-degree bucket / 50-degree box maximum unloaded tipping angles. No-tailgate 8 m3 bucket angle remains unspecified. The supplement also lists gearbox-PTO hydraulic pump alternatives and remote electro-pneumatic in-cab controls. The current factory model page lists 8/10/11.5 m3. Do not assume every body/gearbox combination is interchangeable. Payload 10,000 kg is the current factory model-page value; other factory tables show variant-dependent mass approvals and must not be promoted to selectable ratings without exact build approval. Factory-listed tanks are 300+180 L where the additional tank is fitted. Hardware locks are documented, but exact cab switch layout is not yet confirmed. The 7.49 figure is the drive axle ratio, not a differential ratio.",
                        new[] {
                            TruckDrivelineFeature.InterAxleDifferentialLock,
                            TruckDrivelineFeature.MiddleAxleDifferentialLock,
                            TruckDrivelineFeature.RearAxleDifferentialLock
                        },
                        null,
                        10000f,
                        null,
                        new[] {
                            new TruckDumpBodyOption("bucket-8-tailgate", TruckDumpBodyType.Bucket, 8f, true, true, 55f),
                            new TruckDumpBodyOption("bucket-8-no-tailgate", TruckDumpBodyType.Bucket, 8f, true, false, null),
                            new TruckDumpBodyOption("bucket-10-tailgate", TruckDumpBodyType.Bucket, 10f, true, true, 55f),
                            new TruckDumpBodyOption("box-8_5-tailgate", TruckDumpBodyType.Box, 8.5f, true, true, 50f),
                            new TruckDumpBodyOption("box-11_5-tailgate", TruckDumpBodyType.Box, 11.5f, true, true, 50f)
                        })
                }
            };

        private static readonly string[] LaunchTruckIdOrder =
        {
            "daf-1600-f218",
            "man-tgs-8x4-medium-height-tipper",
            "toyota-da116-1976",
            "ural-next-55571-5121-74",
            "shacman-f3000",
            "renault-kerax-380-34",
            "hino-700-zs-4041"
        };
        private static readonly HashSet<string> LaunchTruckIds =
            new HashSet<string>(LaunchTruckIdOrder, StringComparer.OrdinalIgnoreCase);

        public static bool IsApprovedLaunchTruck(string truckId) =>
            !string.IsNullOrWhiteSpace(truckId) && LaunchTruckIds.Contains(truckId);

        public static bool TryGetResearchSpecification(string truckId, out TruckFleetSpecification specification)
        {
            // No research-only vehicles are currently registered; Ural NEXT is in the launch fleet.
            specification = null;
            return false;
        }

        public static bool TryGet(string truckId, out TruckFleetSpecification specification)
        {
            if (!IsApprovedLaunchTruck(truckId))
            {
                specification = null;
                return false;
            }

            return ById.TryGetValue(truckId, out specification);
        }

        public static IReadOnlyCollection<TruckFleetSpecification> All
        {
            get
            {
                var launchFleet = new List<TruckFleetSpecification>(LaunchTruckIdOrder.Length);
                foreach (string truckId in LaunchTruckIdOrder)
                    if (ById.TryGetValue(truckId, out TruckFleetSpecification specification))
                        launchFleet.Add(specification);
                return launchFleet.AsReadOnly();
            }
        }
    }
}
