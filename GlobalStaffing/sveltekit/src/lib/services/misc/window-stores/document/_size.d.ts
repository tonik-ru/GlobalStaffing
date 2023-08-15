/**
 * A readable store that contains the size of the document (width and height) (debounced).
 * The body position is automatically set to "relative" to measure the
 * scrollHeight of the document.
 */
export declare const documentSize: import("svelte/store").Readable<{
    width: number;
    height: number;
}>;
/**
 * A readable store that contains the size of the document (width and height) (undebounced).
 * The body position is automatically set to "relative" to measure the
 * scrollHeight of the document.
 */
export declare const documentSizeUndebounced: import("svelte/store").Readable<{
    width: number;
    height: number;
}>;
/**
 * A readable store that contains the width of the document (debounced).
 */
export declare const documentWidth: import("svelte/store").Readable<number>;
/**
 * A readable store that contains the width of the document (undebounced).
 */
export declare const documentWidthUndebounced: import("svelte/store").Readable<number>;
/**
 * A readable store that contains the height of the document (debounced).
 * The body position is automatically set to "relative" to measure the
 * scrollHeight of the document.
 */
export declare const documentHeight: import("svelte/store").Readable<number>;
/**
 * A readable store that contains the height of the document (undebounced).
 * The body position is automatically set to "relative" to measure the
 * scrollHeight of the document.
 */
export declare const documentHeightUndebounced: import("svelte/store").Readable<number>;
