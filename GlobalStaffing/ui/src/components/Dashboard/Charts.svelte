<script lang="ts">
  import { HeatmapChart } from '@toast-ui/chart';
  import '@toast-ui/chart/dist/toastui-chart.min.css';
  import { onMount } from 'svelte';

  export let data = {
    categories: {
      x: [],
      y: [],
    },
    series: []
  };

  /* Sample data */
  data = {
    categories: {
      x: ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'June', 'July', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'],
      y: ['Seoul', 'Seattle', 'Sydney', 'Moskva', 'Jungfrau'],
    },
    series: [
      [-3.5, -1.1, 4.0, 11.3, 17.5, 21.5, 24.9, 25.2, 20.4, 13.9, 6.6, -0.6],
      [3.8, 5.6, 7.0, 9.1, 12.4, 15.3, 17.5, 17.8, 15.0, 10.6, 6.4, 3.7],
      [22.1, 22.0, 20.9, 18.3, 15.2, 12.8, 11.8, 13.0, 15.2, 17.6, 19.4, 21.2],
      [-10.3, -9.1, -4.1, 4.4, 12.2, 16.3, 18.5, 16.7, 10.9, 4.2, -2.0, -7.5],
      [-13.2, -13.7, -13.1, -10.3, -6.1, -3.2, 0.0, -0.1, -1.8, -4.5, -9.0, -10.9],
    ],
  };


  const options = {
      chart: { title: 'Prices', height: 400 },
      xAxis: {
        title: 'Hour',
      },
      yAxis: {
        title: 'Day',
      },
      tooltip: {
        formatter: (value) => `${value}`,
      },
      series: {
        dataLabels: { visible: true }
      },
    };

  onMount(() => {
    let el = document.getElementById("heatmap");
    if(el && data){
      const chart = new HeatmapChart({el, data, options});
    }

  })

</script>

<div class='editModuleBody'><h2 class='mSleek_title'>Average Transaction Price</h2>
  <div id="heatmap" style="min-height:400px;"></div>

</div>

