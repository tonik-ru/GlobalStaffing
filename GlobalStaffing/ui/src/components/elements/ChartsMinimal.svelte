<script lang="ts">
    import Chartist from "chartist";
    import "chartist/dist/chartist.min.css"
    import { onMount } from "svelte";

    export let data = [];
    export let size:string = "tiny"; 
    export let className:string = ""; 
    export let width:number = 100;
    export let height:number = 70;
    export let showPoint:boolean = false;
    export let showLine:boolean = true;
    export let showArea:boolean = true;
    export let showLabel:boolean = false;
    export let showGrid:boolean = false;
    export let chartPadding:number = 3;

    let ref;

    onMount(() => {
        if (ref) {
        let el = ref;

        var data = {
            labels: ["1", "2", "3", "4", "5", "6"],
            series: [
            {
                data: [1, 2, 3, 5, 8, 13],
            },
            ],
        };

        var options = {
            showPoint: showPoint,
            showLine: showLine,
            showArea: showArea,
            fullWidth: true,
            showLabel: showLabel,
            axisX: {
                showGrid: showGrid,
                showLabel: showLabel,
                offset: 0
            },
            axisY: {
                showGrid: showGrid,
                showLabel: showLabel,
                offset: 0
            },
            chartPadding: chartPadding,
            low: 0
        };

        var responsiveOptions = [
            // [
            //   "screen and (min-width: 641px) and (max-width: 1024px)",
            //   {
            //     showPoint: false,
            //     axisX: {
            //       labelInterpolationFnc: function (value) {
            //         return "Week " + value;
            //       },
            //     },
            //   },
            // ],
            // [
            //   "screen and (max-width: 640px)",
            //   {
            //     showLine: false,
            //     axisX: {
            //       labelInterpolationFnc: function (value) {
            //         return "W" + value;
            //       },
            //     },
            //   },
            // ],
        ];

        new Chartist.Line(el, data, options);
        }
    });
</script>

<div bind:this={ref} class="bbChartsMin {size} {className}" style="width:100px;height:70px;" />

<style>
    .bbChartsMin.tiny {position: relative;}
    .bbChartsMin.tiny:before {content:""; position: absolute; bottom:0; left:0; width:100%; height:22px; background:linear-gradient(0deg, rgba(255,255,255,1) 10%, rgba(255,255,255,0) 100%); z-index:10;}
    :global(.bbChartsMin.tiny svg) {width:100%; height:100%;}
    :global(.bbChartsMin.tiny svg .ct-line) {stroke-width: 1px !important;}
    :global(.bbChartsMin.tiny svg .ct-point) {stroke-width: 4px !important;}

</style>
