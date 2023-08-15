/**
 * A readable store that contains the current scrolling position (x and y) (debounced).
 */
export declare const windowScroll: import("svelte/store").Readable<{
    x: number;
    y: number;
}>;
/**
 * A readable store that contains the current scrolling position (x and y) (undebounced).
 */
export declare const windowScrollUndebounced: import("svelte/store").Readable<{
    x: number;
    y: number;
}>;
/**
 * A readable store that contains the current scrolling position on the X axis (debounced).
 */
export declare const scrollX: import("svelte/store").Readable<number>;
/**
 * A readable store that contains the current scrolling position on the X axis (undebounced).
 */
export declare const scrollXUndebounced: import("svelte/store").Readable<number>;
/**
 * A readable store that contains the current scrolling position on the Y axis (debounced).
 */
export declare const scrollY: import("svelte/store").Readable<number>;
/**
 * A readable store that contains the current scrolling position on the Y axis (undebounced).
 */
export declare const scrollYUndebounced: import("svelte/store").Readable<number>;
