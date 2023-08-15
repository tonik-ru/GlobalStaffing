/**
 * Shim that provides support for server-side rendering
 * by emulating the window behavior on specific
 * properties and methods used in this library.
 */
export declare const windowShim: (Window & typeof globalThis) | {
    scrollX: number;
    scrollY: number;
    innerWidth: number;
    innerHeight: number;
    addEventListener: (eventName: string, cb: () => unknown) => void;
    removeEventListener: (eventName: string, cb: () => unknown) => void;
    matchMedia: () => {
        addEventListener: (eventName: string, cb: () => unknown) => void;
        removeEventListener: (eventName: string, cb: () => unknown) => void;
        matches: boolean;
    };
};
/**
 * Shim that provides support for server-side rendering
 * by emulating the document behavior on specific
 * properties and methods used in this library.
 */
export declare const documentShim: Document | {
    addEventListener: () => undefined;
    removeEventListener: () => undefined;
    createElement: () => {
        style: Record<string, string>;
        tabIndex: number;
        setAttribute: () => undefined;
        contentWindow: (Window & typeof globalThis) | {
            scrollX: number;
            scrollY: number;
            innerWidth: number;
            innerHeight: number;
            addEventListener: (eventName: string, cb: () => unknown) => void;
            removeEventListener: (eventName: string, cb: () => unknown) => void;
            matchMedia: () => {
                addEventListener: (eventName: string, cb: () => unknown) => void;
                removeEventListener: (eventName: string, cb: () => unknown) => void;
                matches: boolean;
            };
        };
        src: string;
    };
    body: {
        style: {
            position: string;
        };
        appendChild: () => undefined;
    };
};
