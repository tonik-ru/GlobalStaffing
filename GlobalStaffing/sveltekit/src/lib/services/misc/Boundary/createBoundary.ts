import { writable } from 'svelte/store';
const GUARDED_BLOCK_FNS = ['c', 'l', 'h', 'm', 'p', 'a', 'i', 'o', 'd'];

export function createBoundary(Component: any) {
  if (Component.$$render) {
    const render = Component.$$render;
    Component.$$render = (result: any, props: any, bindings: any, slots: any) => {
      const error = writable(undefined);

      try {
        return render(result, { error, ...props }, bindings, slots);
      } catch (e: any) {
        error.set(e);
        return render(result, { error, ...props }, bindings, {});
      }
    };

    return Component;
  }

  function guard(fn: any, onError: any) {
    return function guarded(...args: any) {
      try {
        return fn(...args);
      } catch (err) {
        onError(err);
      }
    };
  }

  return class ErrorBoundaryComponent extends Component {
    constructor(config: any) {
      const error = writable(undefined);

      config.props.$$slots.default = config.props.$$slots.default.map(
        (slot: any) => (...args: any) => {
          const guarded = guard(slot, error.set);
          const block = guarded(...args);

          if (block) {
            for (const fn of GUARDED_BLOCK_FNS) {
              if (block[fn]) block[fn] = guard(block[fn], error.set);
            }
          }

          return block;
        }
      );

      super(config);

      // this.$$set({ error }); // yangqs
    }
  };
}
