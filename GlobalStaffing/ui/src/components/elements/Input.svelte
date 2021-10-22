<!--
    BBA Input
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Input bind:value={propName} label="Phone" />
        <Input bind:value={propName} type="email" required label="Email Address" />

-->

<script lang="ts">

    //import Format from "../../services/utilities/format";
    import { onDestroy, onMount } from 'svelte';
    import { StoreSettings } from "../../services/utilities/general";
    import { Regex } from "../../services/utilities/regex";
    import { Label } from "../../services/elements";


    /* Element options */
    let randomN = Math.floor(Math.random() * 10000);
    export let id = "bbInput-" + randomN;
    export let name = "bbInput-" + randomN;
    export let type : string = "text";
    export let value :any = null;
    export let label = "";
    export let size : string = ""; //lg
    export let className : string = "";
    export let componentClass : string = "";
    export let placeholder : string = "";
    export let format : string = ""; // supported: "currency"
    export let selectAll = undefined;
    export let onInput = undefined;
    export let onKeyPress = undefined;
    export let onKeyUp = undefined;
    export let ref = null;
    export let required = undefined;
    export let max = undefined; // will be used for max number, max date (for expiration date fields)
    export let autoFocus = false;
    /* End element options */

    let error= false;

    /* SET TYPE */
    const setType = (node) => {
        node.type = type;
    };
    /* DATE TYPE - IMPORT CALENDAR */
    let isDate = false;
    let tinyDatePicker = null;
    if (type == "date" || (ref != null && ref["aria-current"] == "date") || isDate) {
        isDate = true;
        type = "text"; // resets to text because if date type, browser will force its own calendar component
        if (value != null && !value.startsWith("000")) {
            value = new Date(value).toLocaleDateString(StoreSettings["hLocale"]);
        } else if (value.startsWith("000")) {value = "";}
        import('tiny-date-picker/dist/tiny-date-picker').then(res => {
            let tiny = res.default;
            tinyDatePicker = tiny(document.querySelector("#"+id), {mode:"dp-below"}).on('select', (_, dp) => value = new Date(dp.state.selectedDate).toLocaleDateString(StoreSettings["hLocale"]));
        });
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
        if (tinyDatePicker!=null) tinyDatePicker.destroy();
    });

    /* HIGHLIGHT ON INPUT FOCUS OPTION */
    let highlightOnFocus = undefined;
    if (selectAll != undefined && value != "") {
        highlightOnFocus = () => {
            ref.select();
        };
    }

    let errorOnBlur = undefined;
    if (required) {
        errorOnBlur = () => {
            if (value == "" || value == null) {
                error = true;
            } else if (type == "email") {
                error = !Regex.Email().test(value);;
            }else {
                error = false;
            }
        }
    }

    let fixTmr;
    function formatFix() {
        clearTimeout(fixTmr);
        fixTmr = setTimeout(()=>  {
            value = ref.value;
        },300);
    }

</script>

<div class="bbInput {className != "" ? " " + className : ""}">
    {#if label != ""}
    <Label text={label}/>
    {/if}
    <!-- bind:this="{ref}" -->
    <input
    id="{id}"
    name="{id != "" && !id.startsWith("bbInput") && name.startsWith("bbInput") ? id : name}"
    use:setType
    on:focus={highlightOnFocus || undefined}
    on:blur={errorOnBlur || undefined}
    class="form-control{componentClass != "" ? " " + componentClass : ""} {size}"
    class:error={error}
    bind:this={ref}
    bind:value="{value}"
    on:input={onInput || undefined}
    on:input={format != "" && ref != null ? formatFix : undefined }
    on:keypress={onKeyPress || undefined}
    on:keyup={onKeyUp || undefined}
    placeholder="{placeholder}"
    aria-current={isDate?"date": undefined}
    aria-required={required}
    aria-valuemax={max || undefined}
    autofocus={autoFocus || undefined}
    {...$$restProps}
    />
</div>