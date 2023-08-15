import type { Readable } from 'svelte/store';
/**
 * A screen size descriptor consists of a name indicating the category (e.g. 'sm', 'md', 'lg', ...),
 * a threshold indicating its validity and an index with
 * respect to other registered breakpoints. The lower
 * the index, the lower the corresponding threshold.
 */
export interface ScreenSize {
    /** Index of the breakpoint, from 0 (lower threshold) to n. of names - 1 */
    index: number;
    /** A value in pixel */
    threshold: number;
    /** A name that identifies the screen size (e.g. 'sm', 'md', 'lg', ...) */
    name: string;
}
export interface MakeScreenSizeStoreParams {
    /** (optional) A list of names identifying the possible screen sizes and that will be associated to the thresholds */
    names?: string[];
    /** A list of thresholds that will be used to determine the current screen size */
    thresholds: number[];
    /** (optional, default 'width') Determines which dimension should be compared to the thresholds, the width or the height of the viewport */
    dimension?: 'width' | 'height';
    /** (optional, default 'min') Determines if the thresholds describe the starting or the ending point of the screen size */
    strategy?: 'max' | 'min';
    /** (optional, default true) Determines if the store should be updated using requestAnimationFrame as a debouncing function or instantly react to the resize event */
    debounced?: boolean;
}
/**
 * Creates a store that indicates the screen size based on the width or height of the viewport
 * @param config.names (optional) A list of names identifying the possible screen sizes and that will be associated to the thresholds
 * @param config.thresholds A list of thresholds that will be used to determine the current screen size
 * @param config.dimension (optional, default 'width') Determines which dimension should be compared to the thresholds, the width or the height of the viewport
 * @param config.strategy (optional, default 'min') Determines if the thresholds describe the starting or the ending point of the screen size
 * @param config.debounced (optional, default true) Determines if the store should be updated using requestAnimationFrame as a debouncing function or instantly react to the resize event
 * @returns a readable store
 */
export declare function makeScreenSizeStore({ names: optionalNames, thresholds, dimension, strategy, debounced, }: MakeScreenSizeStoreParams): Readable<ScreenSize>;
