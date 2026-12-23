// Reduce only fully eligible disks. Keep the eight-sample quadrature for a
// clipped disk, strong normal mapping, cascade misses and penumbra refinement.
// Pairs (2,3) and (6,7) have nearly orthogonal axes and share the full pattern.
// No screen-space randomness, frame index or camera angle enters the choice.
uint adaptiveSunMask;
#ifdef AETHER_SMOOTH_SUN
// Each component is the weight of ONE ray in an antipodal pair.
// Blend normalized quadratures before occlusion. A blocked ray never
// redistributes its weight to the surviving directions.
vec4 sunPairWeight;
#endif
void selectSunSamples(float cosine, float shadingCosine, float radius, float transmission) {
    adaptiveSunMask = 0xffu;
#ifdef AETHER_SMOOTH_SUN
    sunPairWeight = vec4(.125);
#endif
#ifdef AETHER_THIN_SUN
    // Use the material's diffuse transmission, independent of atlas layout and alpha cutout.
    if (transmission <= 0.0) return;
#endif
    if (cosine >= .08 || min(cosine,shadingCosine) <= radius || shadingCosine >= .1) return;
#if defined(AETHER_SMOOTH_SUN)
#if defined(AETHER_FOUR_SUN)
    // Keep both axes. Restore the other two pairs only near hemisphere clipping.
    float reduced = smoothstep(0.0, .012, min(cosine,shadingCosine) - radius);
    sunPairWeight = mix(vec4(.125), vec4(0.0, .25, 0.0, .25), reduced);
    if (reduced == 1.0) adaptiveSunMask = 0xccu;
#else
    // Fade back to the full disk at clipping and at both eligibility limits.
    float reduced = smoothstep(0.0, .012, min(cosine,shadingCosine) - radius)
                  * (1.0 - smoothstep(.072, .08, cosine))
                  * (1.0 - smoothstep(.09, .1, shadingCosine));
    float pair = transmission > 0.0 ? 1.0 - smoothstep(.04, .06, shadingCosine) : 0.0;
    vec4 subset = vec4(0.0, .25 * (1.0 + pair), 0.0, .25 * (1.0 - pair));
    sunPairWeight = mix(vec4(.125), subset, reduced);
    // Keep the entire support of the weighted disk for packet bounds.
    if (reduced == 1.0) adaptiveSunMask = pair == 1.0 ? 0x0cu : 0xccu;
#endif
#elif defined(AETHER_FOUR_SUN)
    adaptiveSunMask = 0xccu;
#else
    bool pair = transmission > 0.0 && shadingCosine < .05;
    adaptiveSunMask = pair ? 0x0cu : 0xccu;
#ifdef AETHER_SUN_COUNTERS
    sunAdd(sunReceiver(), pair ? 9u : 10u, 1u);
#endif
#endif
}
