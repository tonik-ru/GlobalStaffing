export declare enum ColorScheme {
    Light = 0,
    Dark = 1
}
/**
 * A readable store that contains the preferred color scheme (debounced).
 */
export declare const prefersColorScheme: import("svelte/store").Readable<ColorScheme>;
/**
 * A readable store that contains the preferred color scheme (undebounced).
 */
export declare const prefersColorSchemeUndebounced: import("svelte/store").Readable<ColorScheme>;
