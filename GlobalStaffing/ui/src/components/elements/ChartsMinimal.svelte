<script lang="ts">
    import Chartist from "chartist";
    import "chartist/dist/chartist.min.css"
    import { onMount } from "svelte";

    export let categories = [];
    export let series = [];
    export let size:string = "tiny"; 
    export let className:string = ""; 
    export let width:number = 80;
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
            labels: categories,
            series: [
            {
                data: series,
            },
            ],
        };

        var options = {
            showPoint: showPoint,
            showLine: showLine,
            showArea: showArea,
            fullWidth: true,
            fullHeight: true,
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
            low: 0,
            lineSmooth: Chartist.Interpolation.simple({
                divisor: 2,
                fillHoles: false
            })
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

<div bind:this={ref} class="bbChartsMin {size} {className}" style="width:{width}px;height:{height}px;" />

<style>
    .bbChartsMin { position: relative;}
    .bbChartsMin.tiny:before {content:""; position: absolute; bottom:0; left:0; width:100%; height:22px; background:linear-gradient(0deg, rgba(255,255,255,1) 10%, rgba(255,255,255,0) 100%); z-index:10;}
    :global(.bbChartsMin svg) {width:100%; height:100%;}
    :global(.bbChartsMin.tiny svg .ct-line) {stroke-width: 1px !important;}
    :global(.bbChartsMin.tiny svg .ct-point) {stroke-width: 4px !important;}
    :global(.ct-chart-line) {display:table !important; vertical-align:middle;}
    :global(.ct-series-a .ct-area, .ct-series-a .ct-slice-donut-solid, .ct-series-a .ct-slice-pie) {fill:var(--bba-primary)}
    :global(.ct-series-a .ct-bar, .ct-series-a .ct-line, .ct-series-a .ct-point, .ct-series-a .ct-slice-donut) {stroke:var(--bba-primary)}
</style>
