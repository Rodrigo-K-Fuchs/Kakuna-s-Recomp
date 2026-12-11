//! The title's level-of-detail and culling settings, overridden at load
//! (`LARP_LOD_SCALE`, `LARP_SMALL_CULL`, `LARP_VEHICLE_LOD_BIAS`;
//! each off without it): fewer and cheaper draws for the submitting thread.
//!
//! The title reads them from its own settings (`settings.xml` in its storage,
//! `advancedGraphics`: `lodScale`, `smallCullThreshold`, `vehicleLodBias`),
//! and the same values can be set there with no code at all
//! (with the title closed). These switches do it without touching the
//! title's files, for A/B runs and launch scripts: the places in
//! `CSettingsManager::ApplySettings` (+0x22434a0, game_scarlett_master.exe
//! 1.0.2.1)
//! that copy each value from the live settings into the global the engine
//! reads are made to store the value asked for instead. Each place is
//! compared byte for byte first and left alone, said so, if it differs.
//!
//! Ported to larp from Kakuna's Recomp (VIctory-luz), itself from lobomfz/VIctory-xmem (its `detail.rs`, the LOD and culling
//! part only). The places and globals are ToLIManl/VIctory-Hydra's (ecbd78be7, "Stage
//! 14"); the code here is ours. What they did there (RTX 3060, Ryzen 5 5600X,
//! 1080p at 0.667 scale; self-reported, one PC, with other changes in the
//! same step): world draws 4,069 -> 2,674 a frame at 0.35 / 2.5 / 0.5, and
//! 2,369 with the preset of 0.25 / 3.5 / 1.5 and lower shadows; the median
//! 17.4 -> 21.7 fps. trustno1-coder/VIctory-NVIDIA#446 measured the
//! settings file route (RTX 3060, `lodScale` 1.0 -> 0.6 and `grassLod` 0.8
//! -> 0.4 with three effects off): 5,945 draws / 172 ms -> 4,212 / 125 ms at
//! one spot.
//!
//! The title does not leave the scale there: something stores 1.0 into it
//! later (its LOD start-up, +0x1df5040, does; seen once, some 40 s into a
//! run), while the distance made of it stays. So [`apply_asked`] also keeps
//! the globals at what was asked for the rest of the run ([`hold`]).
//!
//! What the picture loses: `lodScale` sets the distance to which the
//! detailed models are drawn, `clamp(lodScale, 0, 1) * 950 + 50` metres
//! (our settings file holds 1.0, 1,000 m; 0.35 is 382 m), so lower-detail
//! models and their pop come nearer. `smallCullThreshold` (1.0 as the title
//! ships) culls small objects sooner the higher it is. `vehicleLodBias`
//! (0.0) picks lower vehicle models the higher it is.
//!
//! Also from xmem: shadow and volumetric cuts, each its own switch and off
//! without it (`LARP_LOW_SHADOWS` 512..2048, `LARP_SHADOW_CASCADES`
//! 1..3, `LARP_SHADOW_DIST=low`, `LARP_GRASS_SHADOWS=0`,
//! `LARP_SHADOW_EXTRAS=0`, `LARP_LOW_VOLUMETRIC=1`,
//! `LARP_VOLUMETRIC_QUALITY` 0..3). These change code only, once.

/// A place in the title's code: its image offset, what it is, and the bytes
/// it must hold before it is changed.
pub(crate) struct Site {
    pub at: usize,
    pub what: &'static str,
    pub bytes: &'static [u8],
}

/// The global the engine reads the world LOD scale from; written by
/// [`LOD_SCALE`], then turned into a distance (`clamp(s, 0, 1) * 950 + 50`
/// into +0x6b520b0) by the call that follows it (+0x5edebc0), from `xmm0`.
pub(crate) const LOD_SCALE_GLOBAL: usize = 0xa15e200;
/// The distance detailed models reach, in metres, made of it ([`LOD_SCALE`]).
pub(crate) const LOD_METRES_GLOBAL: usize = 0x6b520b0;
/// The small-object cull threshold's global ([`SMALL_CULL`]).
pub(crate) const SMALL_CULL_GLOBAL: usize = 0x684984c;
/// The vehicle LOD bias's global, stored by its setter +0x5eef340 (`vmovss
/// [+0x8fe0850], xmm0; ret`), which [`VEHICLE_LOD_BIAS`] calls.
pub(crate) const VEHICLE_LOD_BIAS_GLOBAL: usize = 0x8fe0850;
#[cfg(test)]
pub(crate) const VEHICLE_LOD_BIAS_SETTER: usize = 0x5eef340;

/// +0x224360a: `vmovss xmm0, [rsi+0xd4]` (the settings' `lodScale`) ;
/// `vmovss [+0xa15e200], xmm0`.
pub(crate) const LOD_SCALE: Site = Site {
    at: 0x224360a,
    what: "world LOD scale",
    bytes: &[
        0xc5, 0xfa, 0x10, 0x86, 0xd4, 0x00, 0x00, 0x00, // vmovss xmm0, [rsi+0xd4]
        0xc5, 0xfa, 0x11, 0x05, 0xe6, 0xab, 0xf1, 0x07, // vmovss [rip+0x7f1abe6], xmm0
    ],
};

/// +0x2243651: `vmovss xmm0, [rsi+0x10c]` (`smallCullThreshold`) ;
/// `vmovss [+0x684984c], xmm0`.
pub(crate) const SMALL_CULL: Site = Site {
    at: 0x2243651,
    what: "small-object cull threshold",
    bytes: &[
        0xc5, 0xfa, 0x10, 0x86, 0x0c, 0x01, 0x00, 0x00, // vmovss xmm0, [rsi+0x10c]
        0xc5, 0xfa, 0x11, 0x05, 0xeb, 0x61, 0x60, 0x04, // vmovss [rip+0x46061eb], xmm0
    ],
};

/// +0x2243720: `vmovss xmm0, [rsi+0x184]` (`vehicleLodBias`) ; `call
/// +0x5eef340`.
pub(crate) const VEHICLE_LOD_BIAS: Site = Site {
    at: 0x2243720,
    what: "vehicle LOD bias",
    bytes: &[
        0xc5, 0xfa, 0x10, 0x86, 0x84, 0x01, 0x00, 0x00, // vmovss xmm0, [rsi+0x184]
        0xe8, 0x13, 0xbc, 0xca, 0x03, // call +0x5eef340
    ],
};

// Shadows and volumetrics (also from xmem's `detail.rs`; there they are
// documented in its docs/SETTINGS.md). Each is a code change only, made once
// at load: the title keeps no value of its own here to put back, so nothing
// is held.

/// +0x1ce8bb0: the shadow map size by tier (`mov esi, 1024 ; cmp edx, 3 ;
/// ja ; mov eax, edx ; lea r10, [table] ; mov esi, [r10+rax*4]`, the table
/// `[1536, 1280, 2048, 4096]`).
pub(crate) const SHADOW_RES: Site = Site {
    at: 0x1ce8bb0,
    what: "shadow map resolution",
    bytes: &[
        0x56, 0x57, 0x53, 0x48, 0x83, 0xec, 0x20, 0xbe, 0x00, 0x04, 0x00, 0x00, 0x83, 0xfa, 0x03,
        0x77, 0x0d, 0x89, 0xd0, 0x4c, 0x8d, 0x15, 0x2e, 0x64, 0x6f, 0x04, 0x41, 0x8b, 0x34, 0x82,
        0x48, 0x8b, 0x7c, 0x24, 0x60,
    ],
};

/// +0x5705b63: `mov dword [cascades], 4`, the shadow cascades in use.
pub(crate) const SHADOW_CASCADE_COUNT: Site = Site {
    at: 0x5705b63,
    what: "shadow cascade count",
    bytes: &[0xc7, 0x05, 0xcb, 0x72, 0xdd, 0x02, 0x04, 0x00, 0x00, 0x00],
};

/// +0x5ad09fd: `vmovss xmm0, [rsi+0x1c4]`, the extended shadow distance.
pub(crate) const SHADOW_DIST_EXT: Site = Site {
    at: 0x5ad09fd,
    what: "extended shadow distance",
    bytes: &[0xc5, 0xfa, 0x10, 0x86, 0xc4, 0x01, 0x00, 0x00],
};

/// +0x5ad0a66: `vmovss xmm0, [rsi+0xbc]`, the 4-cascade shadow distance.
pub(crate) const SHADOW_DIST_CASCADES: Site = Site {
    at: 0x5ad0a66,
    what: "4-cascade shadow distance",
    bytes: &[0xc5, 0xfa, 0x10, 0x86, 0xbc, 0x00, 0x00, 0x00],
};

/// +0x22436f4: `mov ecx, [rsi+0x154]` (`shadowGrassShadows`) ; `call`.
pub(crate) const SHADOW_GRASS_CALL: Site = Site {
    at: 0x22436f4,
    what: "grass shadows quality",
    bytes: &[0x8b, 0x8e, 0x54, 0x01, 0x00, 0x00, 0xe8, 0x11, 0x81, 0x68, 0x03],
};

/// +0x5ad0a73: `mov cl, [rsi+0x150]` (`shadowAlphaTintedShadows`) ... `mov
/// al, [rsi+0x159]` (`shadowParticleShadows`), each stored to its global.
pub(crate) const SHADOW_ALPHA_PARTICLE: Site = Site {
    at: 0x5ad0a73,
    what: "alpha-tinted & particle shadows",
    bytes: &[
        0x8a, 0x8e, 0x50, 0x01, 0x00, 0x00, 0xe8, 0xf2, 0x4e, 0x53, 0xfa, 0x88, 0x05, 0xa1, 0xc3,
        0xa0, 0x02, 0x45, 0x31, 0xc9, 0x8a, 0x86, 0x59, 0x01, 0x00, 0x00, 0x88, 0x05, 0xa1, 0xc3,
        0xa0, 0x02,
    ],
};

/// +0x1c9bea0: the volumetric/reflection map size (`128 << setg`, mips
/// `7 + setg`); 128 px and 7 mips with the `setg al` gone.
pub(crate) const VOLUMETRIC_RES: Site = Site {
    at: 0x1c9bea0,
    what: "volumetric/reflection map resolution",
    bytes: &[
        0x31, 0xc0, 0x85, 0xc9, 0xb9, 0x80, 0x00, 0x00, 0x00, 0xc6, 0x05, 0xc4, 0x8b, 0x8b, 0x06,
        0x01, 0x0f, 0x9f, 0xc0, 0xc4, 0xe2, 0x79, 0xf7, 0xc9, 0x89, 0x05, 0x82, 0x57, 0x8b, 0x06,
        0x83, 0xc0, 0x07, 0x89, 0x0d, 0x61, 0x57, 0x8b, 0x06, 0x89, 0x05, 0x5f, 0x57, 0x8b, 0x06,
        0xc3,
    ],
};

/// +0x22436c7: `mov ecx, [rsi+0x194]` (`volumetricsRaymarchQuality`) ;
/// `vzeroupper ; call`.
pub(crate) const VOL_RAYMARCH_CALL: Site = Site {
    at: 0x22436c7,
    what: "volumetrics raymarch quality",
    bytes: &[
        0x8b, 0x8e, 0x94, 0x01, 0x00, 0x00, 0xc5, 0xf8, 0x77, 0xe8, 0xcb, 0x44, 0xc9, 0x03,
    ],
};

/// +0x22436d5: `mov ecx, [rsi+0x190]` (`volumetricsLightingQuality`) ; `call`.
pub(crate) const VOL_LIGHT_CALL: Site = Site {
    at: 0x22436d5,
    what: "volumetrics lighting quality",
    bytes: &[0x8b, 0x8e, 0x90, 0x01, 0x00, 0x00, 0xe8, 0xd0, 0x44, 0xc9, 0x03],
};

/// [`SHADOW_RES`] made to give `px` (512, 768, 1024, 1280, 1536 or 2048):
/// 1024 and below `mov esi, px` and a jump over the lookup; else the tier
/// whose entry it is. `edx` is set either way, as xmem does.
pub(crate) fn shadow_res_code(px: u32) -> Option<Vec<u8>> {
    let mut c = SHADOW_RES.bytes.to_vec();
    let skip = [0xeb, 0x0b]; // jmp over the lookup, to +30
    let look = [0x89, 0xd0]; // mov eax, edx (as the title)
    let (tier, tail) = match px {
        512 | 768 | 1024 => (1u32, skip),
        1280 => (1, look),
        1536 => (0, look),
        2048 => (2, look),
        _ => return None,
    };
    if tail == skip {
        c[7] = 0xbe; // mov esi, px
        c[8..12].copy_from_slice(&px.to_le_bytes());
    }
    c[12] = 0xba; // mov edx, tier
    c[13..17].copy_from_slice(&tier.to_le_bytes());
    c[17..19].copy_from_slice(&tail);
    Some(c)
}

/// [`SHADOW_CASCADE_COUNT`] storing `n` (1 to 3).
pub(crate) fn shadow_cascades_code(n: u32) -> Option<Vec<u8>> {
    (1..=3).contains(&n).then(|| {
        let mut c = SHADOW_CASCADE_COUNT.bytes.to_vec();
        c[6..10].copy_from_slice(&n.to_le_bytes());
        c
    })
}

/// `vxorps xmm0, xmm0, xmm0` and nops in place of an 8-byte `vmovss` load.
const ZERO_XMM0: [u8; 8] = [0xc5, 0xf8, 0x57, 0xc0, 0x90, 0x90, 0x90, 0x90];

/// A `mov ecx, [rsi+d32]` at the start of `site` made `mov ecx, tier ; nop`.
fn ecx_tier_code(site: &Site, tier: u32) -> Vec<u8> {
    let mut c = site.bytes.to_vec();
    c[0] = 0xb9;
    c[1..5].copy_from_slice(&tier.to_le_bytes());
    c[5] = 0x90;
    c
}

/// [`SHADOW_ALPHA_PARTICLE`] with both reads made a zero.
fn shadow_extras_off_code() -> Vec<u8> {
    let mut c = SHADOW_ALPHA_PARTICLE.bytes.to_vec();
    c[0..6].copy_from_slice(&[0xb1, 0x00, 0x90, 0x90, 0x90, 0x90]); // mov cl, 0
    c[20..26].copy_from_slice(&[0xb0, 0x00, 0x90, 0x90, 0x90, 0x90]); // mov al, 0
    c
}

/// [`VOLUMETRIC_RES`] with `setg al` made nops.
fn low_volumetric_code() -> Vec<u8> {
    let mut c = VOLUMETRIC_RES.bytes.to_vec();
    c[16..19].copy_from_slice(&[0x90, 0x90, 0x90]);
    c
}

fn env_word(var: &str) -> Option<String> {
    std::env::var(var).ok().map(|s| s.trim().to_ascii_lowercase())
}

/// `LARP_LOW_SHADOWS`: 512, 768, 1024, 1280, 1536, 2048 (or low = 1280,
/// med = 1536, high = 2048).
pub(crate) fn parse_shadow_res(s: &str) -> Option<u32> {
    match s {
        "low" => Some(1280),
        "med" => Some(1536),
        "high" => Some(2048),
        s => s.parse().ok().filter(|p| [512, 768, 1024, 1280, 1536, 2048].contains(p)),
    }
}

/// `LARP_VOLUMETRIC_QUALITY`: 0 to 3 (or low, med, high, ultra).
pub(crate) fn parse_volumetric_quality(s: &str) -> Option<u32> {
    match s {
        "0" | "low" => Some(0),
        "1" | "med" => Some(1),
        "2" | "high" => Some(2),
        "3" | "ultra" => Some(3),
        _ => None,
    }
}

fn asked_word(var: &str, words: &[&str]) -> bool {
    env_word(var).is_some_and(|s| words.contains(&s.as_str()))
}

/// `rel32` from the end of an instruction at image offset `next` to `to`.
fn rel(to: usize, next: usize) -> [u8; 4] {
    ((to as i64 - next as i64) as i32).to_le_bytes()
}

/// What goes at [`LOD_SCALE`] (16 bytes): `mov eax, scale ; mov
/// [+0xa15e200], eax ; vmovd xmm0, eax ; nop`, so the call after it is
/// handed the same value in `xmm0`.
pub(crate) fn lod_scale_code(scale: f32) -> Vec<u8> {
    let mut c = vec![0xb8];
    c.extend(scale.to_bits().to_le_bytes());
    c.extend([0x89, 0x05]);
    c.extend(rel(LOD_SCALE_GLOBAL, LOD_SCALE.at + c.len() + 4));
    c.extend([0xc5, 0xf9, 0x6e, 0xc0, 0x90]);
    c
}

/// `mov dword [rip+d], value` storing to `global` from an instruction at
/// `at`, padded with `nop` to `len` bytes.
fn store_code(at: usize, global: usize, value: f32, len: usize) -> Vec<u8> {
    let mut c = vec![0xc7, 0x05];
    // (The displacement counts from the end of the instruction, past its
    // four bytes of value.)
    c.extend(rel(global, at + c.len() + 8));
    c.extend(value.to_bits().to_le_bytes());
    c.resize(len, 0x90);
    c
}

/// What goes at [`SMALL_CULL`] (16 bytes): the threshold stored to its
/// global.
pub(crate) fn small_cull_code(threshold: f32) -> Vec<u8> {
    store_code(
        SMALL_CULL.at,
        SMALL_CULL_GLOBAL,
        threshold,
        SMALL_CULL.bytes.len(),
    )
}

/// What goes at [`VEHICLE_LOD_BIAS`] (13 bytes): the bias stored to the
/// global its setter writes, the setter not called.
pub(crate) fn vehicle_lod_bias_code(bias: f32) -> Vec<u8> {
    store_code(
        VEHICLE_LOD_BIAS.at,
        VEHICLE_LOD_BIAS_GLOBAL,
        bias,
        VEHICLE_LOD_BIAS.bytes.len(),
    )
}

/// A number in `range`; unset, empty, `0` or `off` is `None` (the title's
/// own value), as is anything else (said why).
fn asked(var: &str, range: std::ops::RangeInclusive<f32>) -> Option<f32> {
    let spec = std::env::var(var).ok()?;
    let value = parse(&spec, range.clone());
    if value.is_none() && !is_off(&spec) {
        eprintln!(
            "VIctory: {var}={spec}: expected {} to {}, or 0/off for the title's own",
            range.start(),
            range.end()
        );
    }
    value
}

fn is_off(spec: &str) -> bool {
    let s = spec.trim();
    s.is_empty() || s == "0" || s.eq_ignore_ascii_case("off")
}

fn parse(spec: &str, range: std::ops::RangeInclusive<f32>) -> Option<f32> {
    if is_off(spec) {
        return None;
    }
    spec.trim()
        .parse::<f32>()
        .ok()
        .filter(|v| v.is_finite() && *v != 0.0 && range.contains(v))
}

/// `LARP_LOD_SCALE=<s>`, 0.05 to 1.0 (Hydra's preset: 0.35, then 0.25).
pub(crate) fn asked_lod_scale() -> Option<f32> {
    asked("LARP_LOD_SCALE", 0.05..=1.0)
}

/// `LARP_SMALL_CULL=<t>`, 0.25 to 128 (the title's own 1.0; Hydra's
/// preset: 2.5, then 3.5).
pub(crate) fn asked_small_cull() -> Option<f32> {
    asked("LARP_SMALL_CULL", 0.25..=128.0)
}

/// `LARP_VEHICLE_LOD_BIAS=<b>`, -2 to 4 (the title's own 0.0; Hydra's
/// preset: 0.5, then 1.5).
pub(crate) fn asked_vehicle_lod_bias() -> Option<f32> {
    asked("LARP_VEHICLE_LOD_BIAS", -2.0..=4.0)
}

/// Keeps `held` (globals by their offsets, and their values) at those values:
/// looked at twice a second, put back if the title stored another, and said
/// the first times.
#[cfg(windows)]
fn hold(base: usize, held: Vec<(usize, f32)>) {
    let spawned = std::thread::Builder::new()
        .name("larp-lod".into())
        .spawn(move || {
            let mut said = 0;
            loop {
                std::thread::sleep(std::time::Duration::from_millis(500));
                for &(offset, value) in &held {
                    let at = (base + offset) as *mut u32;
                    // SAFETY: an aligned global in the data of the title's
                    // image, which stays mapped; the title reads and writes
                    // it with plain 32-bit loads and stores as well.
                    let was = f32::from_bits(unsafe { at.read_volatile() });
                    if was == value {
                        continue;
                    }
                    // SAFETY: as above.
                    unsafe { at.write_volatile(value.to_bits()) };
                    if said < 16 {
                        said += 1;
                        tracing::info!(
                            global = format_args!("{offset:#x}"),
                            was,
                            now = value,
                            "detail: put back to what was asked"
                        );
                    }
                }
            }
        });
    if let Err(e) = spawned {
        tracing::warn!(error = %e, "detail: no thread to keep the values asked for");
    }
}

/// What a switch asks: the place, its code, its value for the log, and the
/// globals kept at their values.
#[cfg(windows)]
type Asked = (&'static Site, Vec<u8>, String, Vec<(usize, f32)>);

/// Applies what the switches ask for, and keeps it so ([`hold`]); a line
/// each in the log and on standard output.
///
/// # Safety
/// The image of `size` bytes at `base` stays mapped and no thread runs its
/// code yet.
#[cfg(windows)]
pub unsafe fn apply_asked(base: usize, size: usize) {
    let mut asked: Vec<Asked> = Vec::new();
    if let Some(s) = asked_lod_scale() {
        let metres = s.clamp(0.0, 1.0) * 950.0 + 50.0;
        asked.push((
            &LOD_SCALE,
            lod_scale_code(s),
            format!("{s} ({metres:.0} m)"),
            vec![(LOD_SCALE_GLOBAL, s), (LOD_METRES_GLOBAL, metres)],
        ));
    }
    if let Some(t) = asked_small_cull() {
        asked.push((
            &SMALL_CULL,
            small_cull_code(t),
            format!("{t}"),
            vec![(SMALL_CULL_GLOBAL, t)],
        ));
    }
    if let Some(b) = asked_vehicle_lod_bias() {
        asked.push((
            &VEHICLE_LOD_BIAS,
            vehicle_lod_bias_code(b),
            format!("{b}"),
            vec![(VEHICLE_LOD_BIAS_GLOBAL, b)],
        ));
    }
    let mut once = |site: &'static Site, code: Vec<u8>, value: String| {
        asked.push((site, code, value, Vec::new()))
    };
    if let Some((px, code)) = env_word("LARP_LOW_SHADOWS")
        .and_then(|s| parse_shadow_res(&s))
        .and_then(|px| Some((px, shadow_res_code(px)?)))
    {
        once(&SHADOW_RES, code, format!("{px}px"));
    }
    if let Some((n, code)) = env_word("LARP_SHADOW_CASCADES")
        .and_then(|s| s.parse::<u32>().ok())
        .and_then(|n| Some((n, shadow_cascades_code(n)?)))
    {
        once(&SHADOW_CASCADE_COUNT, code, format!("{n}"));
    }
    if asked_word("LARP_SHADOW_DIST", &["0", "low", "min", "off"]) {
        once(&SHADOW_DIST_EXT, ZERO_XMM0.to_vec(), "min".into());
        once(&SHADOW_DIST_CASCADES, ZERO_XMM0.to_vec(), "min".into());
    }
    if asked_word("LARP_GRASS_SHADOWS", &["0", "off", "low", "false"]) {
        once(&SHADOW_GRASS_CALL, ecx_tier_code(&SHADOW_GRASS_CALL, 0), "off".into());
    }
    if asked_word("LARP_SHADOW_EXTRAS", &["0", "off", "false"]) {
        once(&SHADOW_ALPHA_PARTICLE, shadow_extras_off_code(), "off".into());
    }
    if asked_word("LARP_LOW_VOLUMETRIC", &["1", "on", "low", "128"]) {
        once(&VOLUMETRIC_RES, low_volumetric_code(), "128px/7mips".into());
    }
    if let Some(q) = env_word("LARP_VOLUMETRIC_QUALITY").and_then(|s| parse_volumetric_quality(&s)) {
        once(&VOL_RAYMARCH_CALL, ecx_tier_code(&VOL_RAYMARCH_CALL, q), format!("{q}"));
        once(&VOL_LIGHT_CALL, ecx_tier_code(&VOL_LIGHT_CALL, q), format!("{q}"));
    }
    let mut held = Vec::new();
    for (site, code, value, globals) in asked {
        let offset = format!("{:#x}", site.at);
        if site.at + site.bytes.len() > size || code.len() != site.bytes.len() {
            tracing::warn!(site = %offset, what = site.what, "detail: not patched, outside the image");
            continue;
        }
        // SAFETY: the caller's promise; the bytes are compared first.
        match unsafe { larp_loader::callhook::patch_bytes(base + site.at, site.bytes, &code) } {
            Ok(()) => {
                tracing::info!(site = %offset, what = site.what, value, "detail: patched");
                held.extend(globals);
            }
            Err(e) => tracing::warn!(site = %offset, what = site.what, error = %e, "detail: not patched (another build?)"),
        }
    }
    if !held.is_empty() {
        hold(base, held);
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    /// Where the `rel32` ending at `end` of `code` placed at `at` points.
    fn target(at: usize, code: &[u8], end: usize) -> usize {
        (at as i64
            + end as i64
            + i64::from(i32::from_le_bytes(code[end - 4..end].try_into().unwrap())))
            as usize
    }

    #[test]
    fn the_places_are_the_titles_reads_of_its_settings() {
        // Each stores (or calls) where the module says.
        assert_eq!(target(LOD_SCALE.at, LOD_SCALE.bytes, 16), LOD_SCALE_GLOBAL);
        assert_eq!(
            target(SMALL_CULL.at, SMALL_CULL.bytes, 16),
            SMALL_CULL_GLOBAL
        );
        assert_eq!(
            target(VEHICLE_LOD_BIAS.at, VEHICLE_LOD_BIAS.bytes, 13),
            VEHICLE_LOD_BIAS_SETTER
        );
    }

    #[test]
    fn the_codes_store_the_value_where_the_title_did() {
        let lod = lod_scale_code(0.35);
        assert_eq!(lod.len(), LOD_SCALE.bytes.len());
        assert_eq!(lod[0], 0xb8);
        assert_eq!(
            f32::from_bits(u32::from_le_bytes(lod[1..5].try_into().unwrap())),
            0.35
        );
        assert_eq!(lod[5..7], [0x89, 0x05]);
        assert_eq!(target(LOD_SCALE.at, &lod, 11), LOD_SCALE_GLOBAL);
        assert_eq!(
            lod[11..],
            [0xc5, 0xf9, 0x6e, 0xc0, 0x90],
            "vmovd xmm0, eax ; nop"
        );

        for (site, global, code) in [
            (&SMALL_CULL, SMALL_CULL_GLOBAL, small_cull_code(2.5)),
            (
                &VEHICLE_LOD_BIAS,
                VEHICLE_LOD_BIAS_GLOBAL,
                vehicle_lod_bias_code(-0.5),
            ),
        ] {
            assert_eq!(code.len(), site.bytes.len());
            assert_eq!(code[..2], [0xc7, 0x05], "mov dword [rip+d], imm32");
            // The displacement counts from the end of the 10-byte instruction.
            let disp = i32::from_le_bytes(code[2..6].try_into().unwrap());
            assert_eq!((site.at as i64 + 10 + i64::from(disp)) as usize, global);
            assert!(code[10..].iter().all(|&b| b == 0x90));
        }
        assert_eq!(
            f32::from_bits(u32::from_le_bytes(
                small_cull_code(2.5)[6..10].try_into().unwrap()
            )),
            2.5
        );
        assert_eq!(
            f32::from_bits(u32::from_le_bytes(
                vehicle_lod_bias_code(-0.5)[6..10].try_into().unwrap()
            )),
            -0.5
        );
    }

    #[test]
    fn switches_parse() {
        assert_eq!(parse("0.35", 0.05..=1.0), Some(0.35));
        assert_eq!(parse(" 1 ", 0.05..=1.0), Some(1.0));
        assert_eq!(parse("0", 0.05..=1.0), None);
        assert_eq!(parse("off", 0.05..=1.0), None);
        assert_eq!(parse("", 0.05..=1.0), None);
        assert_eq!(parse("1.5", 0.05..=1.0), None);
        assert_eq!(parse("0.01", 0.05..=1.0), None);
        assert_eq!(parse("nan", 0.05..=1.0), None);
        assert_eq!(parse("-0.5", -2.0..=4.0), Some(-0.5));
        assert_eq!(parse("3.5", 0.25..=16.0), Some(3.5));
        assert_eq!(parse_shadow_res("1024"), Some(1024));
        assert_eq!(parse_shadow_res("low"), Some(1280));
        assert_eq!(parse_shadow_res("4096"), None);
        assert_eq!(parse_volumetric_quality("0"), Some(0));
        assert_eq!(parse_volumetric_quality("4"), None);
    }

    #[test]
    fn the_shadow_and_volumetric_codes_keep_each_place_whole() {
        // The same length and the instruction after each change untouched.
        for px in [512, 768, 1024, 1280, 1536, 2048] {
            let c = shadow_res_code(px).unwrap();
            assert_eq!(c.len(), SHADOW_RES.bytes.len());
            assert_eq!(c[..7], SHADOW_RES.bytes[..7], "the pushes and sub rsp stay");
            assert_eq!(c[19..], SHADOW_RES.bytes[19..], "the lookup and what follows stay");
            assert_eq!(c[12], 0xba, "mov edx, imm32");
            if px <= 1024 {
                assert_eq!(c[17..19], [0xeb, 0x0b]);
                // The jump lands on the instruction the title's `ja` does (+30).
                assert_eq!(19 + 0x0b, 30);
                assert_eq!(17 + SHADOW_RES.bytes[16] as usize, 30);
                assert_eq!(u32::from_le_bytes(c[8..12].try_into().unwrap()), px);
            } else {
                // The table's entry for the tier is the size asked for.
                let tier = u32::from_le_bytes(c[13..17].try_into().unwrap()) as usize;
                assert_eq!([1536, 1280, 2048, 4096][tier], px);
                assert_eq!(c[7..12], SHADOW_RES.bytes[7..12]);
            }
        }
        assert!(shadow_res_code(4096).is_none());
        assert_eq!(shadow_cascades_code(3).unwrap()[6..10], [3, 0, 0, 0]);
        assert!(shadow_cascades_code(0).is_none() && shadow_cascades_code(4).is_none());
        for (site, code) in [
            (&SHADOW_GRASS_CALL, ecx_tier_code(&SHADOW_GRASS_CALL, 0)),
            (&VOL_RAYMARCH_CALL, ecx_tier_code(&VOL_RAYMARCH_CALL, 2)),
            (&VOL_LIGHT_CALL, ecx_tier_code(&VOL_LIGHT_CALL, 2)),
        ] {
            assert_eq!(site.bytes[..2], [0x8b, 0x8e], "mov ecx, [rsi+d32]");
            assert_eq!(code[0], 0xb9);
            assert_eq!(code[5], 0x90);
            assert_eq!(code[6..], site.bytes[6..], "the call stays");
        }
        let extras = shadow_extras_off_code();
        assert_eq!(SHADOW_ALPHA_PARTICLE.bytes[0..2], [0x8a, 0x8e]);
        assert_eq!(SHADOW_ALPHA_PARTICLE.bytes[20..22], [0x8a, 0x86]);
        assert_eq!(extras[6..20], SHADOW_ALPHA_PARTICLE.bytes[6..20]);
        assert_eq!(extras[26..], SHADOW_ALPHA_PARTICLE.bytes[26..]);
        let vol = low_volumetric_code();
        assert_eq!(VOLUMETRIC_RES.bytes[16..19], [0x0f, 0x9f, 0xc0], "setg al");
        assert_eq!(vol[..16], VOLUMETRIC_RES.bytes[..16]);
        assert_eq!(vol[19..], VOLUMETRIC_RES.bytes[19..]);
        for site in [&SHADOW_DIST_EXT, &SHADOW_DIST_CASCADES] {
            assert_eq!(site.bytes[..4], [0xc5, 0xfa, 0x10, 0x86], "vmovss xmm0, [rsi+d32]");
            assert_eq!(ZERO_XMM0.len(), site.bytes.len());
        }
    }
}
