<script lang="ts">
  import { HeatmapChart } from '@toast-ui/chart';
  import '@toast-ui/chart/dist/toastui-chart.min.css';
  import { onMount } from 'svelte';
  import { device } from '../../services/utilities/general';

  export let chartData;

  let ref;

  const theme = {
      // series: {
      //     startColor: "#CCCDCF",
      //     endColor: "#11181D",
      //     borderWidth: 1,
      //     borderColor: '#ffffff',
      //     select: {
      //         color: '#fff',
      //         borderWidth: 2,
      //         borderColor: '#80CEE1',
      //     }
      // }
  };

  let options = {
      chart: {},
      xAxis: {
        title: 'Hour',
      },
      yAxis: {
        title: 'Day',
      },
      tooltip: {
        formatter: (value) => `${value}`,
      },
      theme,
      // legend: {
      //     align: 'bottom',
      // },
      series: {
        dataLabels: { visible: true }
      },
    };

  onMount(() => {
    
    if(ref && chartData){
      let el = ref;

      let chartOptions = {title: chartData.title, height: 400 };
      options.chart = chartOptions;

      const data = {
        categories: {
              x: chartData.x,
              y: chartData.y,
          },
        series: [
          chartData.series1,
          chartData.series2,
          chartData.series3,
          chartData.series4,
          chartData.series5,
          chartData.series6,
          chartData.series7,
        ],
      }
      const chart = new HeatmapChart({el, data, options});
    }

  })

</script>

<div class='editModuleBody'>
  <h2 class='chart-title'>Average Transaction Price</h2>
  <div bind:this={ref} style="min-height:400px;"></div>

</div>

<style>
  .chart-title { line-height: 23px; font-size: 23px; text-align: center; margin-bottom: 25px; font-weight: 600; display: inline-block; margin: 0; }
</style>