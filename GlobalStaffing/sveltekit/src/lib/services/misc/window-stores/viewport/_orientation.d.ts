export declare enum Orientation {
    Landscape = 0,
    Portrait = 1
}
/**
 * A readable store that indicates whether the viewport is in landscape or portrait mode (debounced).
 */
export declare const orientation: import("svelte/store").Readable<Orientation>;
/**
 * A readable store that indicates whether the viewport is in landscape or portrait mode (undebounced).
 */
export declare const orientationUndebounced: import("svelte/store").Readable<Orientation>;
