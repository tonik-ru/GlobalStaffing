<script lang="ts">
  import { SvgIcon, Input } from '../../services/elements';
 
  export let elementId : string = '';
  export let parentDiv = ''; // parent elements class name
  export let childDiv = ''; // child elements class name

  let isSearching = false;
  let searchString = '';
  let recSearchTmr;

  const handleSearch = () => {
    clearTimeout(recSearchTmr);

    recSearchTmr = setTimeout( () => {
        isSearching = true;

        var filter, table, tr, td, i, txtValue;
        filter = searchString.toUpperCase();
        table = document.getElementById(elementId);
        tr = table.querySelectorAll(`.${parentDiv}`);

        // Loop through all table rows, and hide those who don't match the search query
        for (i = 0; i < tr.length; i++) {
            td = tr[i].querySelectorAll(`.${childDiv}`);
            var found = false;
            tdsearch: for (let a = 0; a < td.length; a++) {
                if (td[a]) {
                    txtValue = td[a].textContent || td[a].innerText;
                    if (txtValue.toUpperCase().indexOf(filter) > -1) {
                        found = true;
                        break tdsearch;
                    } else {
                        found = false;
                    }
                }
            }
            if (found) {
                tr[i]["style"].display = "";
            } else {
                tr[i]["style"].display = "none";
            }
        }
        setTimeout(function () {
            isSearching = false;
        }, 200);
    }, 250);
  }

</script>

<div class="bbSearch recSearchWrp mt-4">
  <div class="searchIcon">
    {#if isSearching}
      <SvgIcon icon="animated-fixed-loader" fill="grey" className="svg-16" />
    {:else}
      <SvgIcon icon="search-find" fill="grey" className="svg-16" />
    {/if}
  </div>
  
    <Input type="text" id="recSearchA" style="padding-left: 30px;"  bind:value={searchString} onKeyUp="{handleSearch}" placeholder="Search..." autocomplete="off" />

</div>

<style>

  .searchIcon {
    position: absolute;
    top: 7px;
    margin-left: 10px;
  }
</style>
