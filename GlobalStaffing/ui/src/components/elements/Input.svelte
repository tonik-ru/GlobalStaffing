<!--
    BBA Input
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Context items={[
            {name: "Edit", value: "1", click: () => functionName(optionalArg) },
            {name: "Remove", value: "0" }
            ]}>
        </Context>
-->

<script lang="ts">

    //import Format from "../../services/utilities/format";
    import { onDestroy, onMount } from 'svelte';
    import { StoreSettings } from "../../services/utilities/general";


    /* Element options */
    let randomN = Math.floor(Math.random() * 10000);
    export let id = "bbInput-" + randomN;
    export let name = "bbInput-" + randomN;
    export let type : string = "text";
    export let value :any = null;
    export let label = "";
    export let className : string = "";
    export let componentClass : string = "";
    export let placeholder : string = "";
    export let format : string = ""; // supported: "currency"
    export let selectAll = undefined;
    export let onInput = undefined;
    export let ref = null;
    /* End element options */

    /* SET TYPE */
    const setType = (node) => {
        node.type = type;
    };
    /* DATE TYPE - IMPORT CALENDAR */
    let isDate = false;
    if (type == "date" || (ref != null && ref["aria-current"] == "date")) {
        isDate = true;
        type = "text"; // resets to text because if date type, browser will force its own calendar component
        if (value != null && !value.startsWith("000")) {
            value = new Date(value).toLocaleDateString(StoreSettings["hLocale"]);
        } else if (value.startsWith("000")) {value = "";}
        import('tiny-date-picker/dist/tiny-date-picker').then(res => {
            let tiny = res.default;
            tiny(document.querySelector("#"+id), {mode:"dp-below"}).on('select', (_, dp) => value = new Date(dp.state.selectedDate).toLocaleDateString(StoreSettings["hLocale"]));
        });
        // import('tiny-date-picker').then(res => {
        //     res.default({ input: ref, mode:"dp-below"  })
        // })
    }

    onMount(()=> {
        if (format != "") {
            import('../../services/utilities/format').then(res => {
                if (format.toLowerCase() == "currency") {
                    new res.default().Currency(ref)
                } 
            });
        }
    });

    onDestroy(() => {
        value = "";
    });

    /* HIGHLIGHT ON INPUT FOCUS OPTION */
    let highlightOnFocus = undefined;
    if (selectAll != undefined && value != "") {
        highlightOnFocus = () => {
            ref.select();
        };
    }

    let fixTmr;
    function formatFix() {
        clearTimeout(fixTmr);
        fixTmr = setTimeout(()=>  {
            value = ref.value;
        },300);
    }
</script>

<div class="bbInput w100{className != "" ? " " + className : ""}">
    {#if label != ""}
    <span class="form-label">{label}</span>
    {/if}
    <!-- bind:this="{ref}" -->
    <input
    id="{id}"
    name="{id != "" && !id.startsWith("bbInput") && name.startsWith("bbInput") ? id : name}"
    use:setType
    on:focus={highlightOnFocus || undefined}
    class="form-control{componentClass != "" ? " " + componentClass : ""}"
    bind:this={ref}
    bind:value="{value}"
    on:input={onInput || undefined}
    on:input={format != "" && ref != null ? formatFix : undefined }
    placeholder="{placeholder}"
    aria-current={isDate?"date": undefined}
    {...$$restProps}
    />
</div>