<script lang="ts">
  import { HeatmapChart } from '@toast-ui/chart';
  import '@toast-ui/chart/dist/toastui-chart.min.css';
  import { onMount } from 'svelte';
  import { device } from '../../services/utilities/general';

  export let chartData;

  let chartOptions = {title: 'Prices', height: 400};
  let ref;

  const theme = {
      series: {
          startColor: "#CCCDCF",
          endColor: "#11181D",
          borderWidth: 1,
          borderColor: '#ffffff',
          select: {
              color: '#fff',
              borderWidth: 2,
              borderColor: '#80CEE1',
          }
      }
  };

  const options = {
      chart: chartOptions,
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
      legend: {
          align: 'bottom',
      },
      series: {
        dataLabels: { visible: true }
      },
    };

  onMount(() => {
    
    if(ref && chartData){
      let el = ref;
      
      const data = {
        categories: {
              x: chartData.x,
              y: chartData.y,
          },
        series: [
          // chartData.series1,
          // chartData.series2,
          // chartData.series3,
          // chartData.series4,
          // chartData.series5,
          // chartData.series6,
          // chartData.series7,
          [3, 4, 5, 6],
          [33, 34, 35, 3],
          [13, 14, 15, 16],
          [3, 4, 51, 61],
          [3, 4, 51, 16],
          [3, 14, 51, 66],
          [3, 4, 15, 62],
        ],
      }
      const chart = new HeatmapChart({el, data, options});
    }

  })

</script>

<div class='editModuleBody'>
  <h2 class='mSleek_title'>Average Transaction Price</h2>
  <div bind:this={ref} style="min-height:400px;"></div>

</div>