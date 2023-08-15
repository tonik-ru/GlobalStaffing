import { readable } from 'svelte/store';
import { debounce } from '@cdellacqua/debounce';
import { windowShim } from '../ssr-shim.js';
export var ColorScheme;
(function (ColorScheme) {
    ColorScheme[ColorScheme["Light"] = 0] = "Light";
    ColorScheme[ColorScheme["Dark"] = 1] = "Dark";
})(ColorScheme || (ColorScheme = {}));
let colorSchemeMediaQuery;
function getColorSchemeMediaQuery() {
    if (!colorSchemeMediaQuery) {
        colorSchemeMediaQuery = windowShim.matchMedia('(prefers-color-scheme: dark)');
    }
    return colorSchemeMediaQuery;
}
function getColorScheme() {
    return getColorSchemeMediaQuery().matches ? ColorScheme.Dark : ColorScheme.Light;
}
function makeColorSchemeStore(debounced) {
    let previousValue;
    return readable(undefined, (set) => {
        const update = () => {
            const currentValue = getColorScheme();
            if (currentValue !== previousValue) {
                previousValue = currentValue;
                set(currentValue);
            }
        };
        update();
        const changeHandler = debounced ? debounce(update) : update;
        getColorSchemeMediaQuery().addEventListener('change', changeHandler);
        return () => {
            getColorSchemeMediaQuery().removeEventListener('change', changeHandler);
        };
    });
}
/**
 * A readable store that contains the preferred color scheme (debounced).
 */
export const prefersColorScheme = makeColorSchemeStore(true);
/**
 * A readable store that contains the preferred color scheme (undebounced).
 */
export const prefersColorSchemeUndebounced = makeColorSchemeStore(false);
