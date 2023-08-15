/**
 * A readable store that contains the size of the viewport (innerWidth and innerHeight of the window) (debounced).
 */
export declare const viewportSize: import("svelte/store").Readable<{
    width: number;
    height: number;
}>;
/**
 * A readable store that contains the size of the viewport (innerWidth and innerHeight of the window) (undebounced).
 */
export declare const viewportSizeUndebounced: import("svelte/store").Readable<{
    width: number;
    height: number;
}>;
/**
 * A readable store that contains the innerWidth of the window (debounced).
 */
export declare const innerWidth: import("svelte/store").Readable<number>;
/**
 * A readable store that contains the innerWidth of the window (undebounced).
 */
export declare const innerWidthUndebounced: import("svelte/store").Readable<number>;
/**
 * A readable store that contains the innerHeight of the window (debounced).
 */
export declare const innerHeight: import("svelte/store").Readable<number>;
/**
 * A readable store that contains the innerHeight of the window (undebounced).
 */
export declare const innerHeightUndebounced: import("svelte/store").Readable<number>;
