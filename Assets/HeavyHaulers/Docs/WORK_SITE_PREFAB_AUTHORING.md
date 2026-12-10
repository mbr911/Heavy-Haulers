# Work-site prefab authoring

The Unity Editor menu `Heavy Haulers > World > Create Work-Site Prefab` creates a reusable work-site prefab shell under `Assets/HeavyHaulers/World/WorkSites`.

The shell contains:
- A canonical `WorldWorkSiteIdentity` with the entered site and region IDs.
- A `WorldWorkSiteRoadAccess` link and a child `RoadAccessPoint` transform.
- A trigger collider plus `MaterialLoadingStation` for supplier/quarry kinds.
- A trigger collider plus `ContractDeliveryZone` when contract deliveries are enabled.
- A deterministic initial stockpile ID derived from the site ID.

This is authoring scaffolding, not a finished site. The author must still assign a material definition, verify density and stock/pricing data, configure contract definitions and board assignments, position the entrance against the selected road route, add approved site visuals/collision and validate the prefab with the world integration audit in Unity. The generated trigger is a provisional 12 m × 12 m authoring volume, not a measured production loading yard.

The tool deliberately does not choose city geography, supplier values, contract economics, or art assets.
