<script lang="ts">

  import {Table,Device,SvgIcon} from './../../services/elements'
  import {device} from './../../services/utilities/general'

  let randomN = Math.floor(Math.random() * 10000);
  export let id : string = 'dg-' + randomN;
  export let search : boolean = false;
  export let className : string = "";

  let searchString = '';
  let isSearching = false;
  let recSearchTmr;
  function searchTable(){
    clearTimeout(recSearchTmr);
    recSearchTmr = setTimeout(function () {
        isSearching = true;

        var filter, table, tr, td, i, txtValue;
        filter = searchString.toUpperCase();
        table = document.getElementById(id);
        tr = table.querySelectorAll(".grid-row");

        // Loop through all table rows, and hide those who don't match the search query
        for (i = 0; i < tr.length; i++) {
            td = tr[i].querySelectorAll(".grid-column");
            var found = false;
            tdsearch: for (let a = 0; a < td.length; a++) {
                if (td[a]) {
                    txtValue = td[a].textContent || td[a].innerText;
                    if (txtValue.toUpperCase().indexOf(filter) > -1) {
                        //tr[i].style.display = "";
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

  const clearSearch = () => {
    searchString = '';
    searchTable();
  }

</script>

<div id={id} class="{!$device.mobile ? "grid_regular borderRadius shadow-normal" : "dt w100"} {className}">
  {#if search && id}
    <!-- id is mendatory for search feature -->
    <div class="dgSearch mt-4 mt-md-0 p-r z2 p-0 p-md-3 mb-4 mb-md-0">
      <span class="p-a z3 top-50 translate-middle-y ms-3" style="height:23px">
        {#if isSearching}
          <SvgIcon icon="animated-fixed-loader" fill="grey" className="svg-16" />
        {:else}
          <SvgIcon icon="search-find" fill="grey" className="svg-16" />
        {/if}
      </span>
      <input type="text" id="recSearchA" class="recSearch form-control pl40 pr40" bind:value={searchString} on:keyup="{searchTable}" on:paste="{searchTable}" placeholder="Search..." autocomplete="off">

      {#if searchString != ''}
        <span class="p-a z3 top-50 translate-middle-y " style="right: 25px; cursor: pointer;" on:click={clearSearch}>
          <span class="bg-default p5 br-100 d-flex justify-content-center align-items-center" style="width:24px; height:24px;">
            <SvgIcon icon="close" className="svg-10 p0 m0" />
          </span>
        </span>
      {/if}


    </div>
  {/if}
  <div class="dataGrid">
    <slot />
  </div>
</div>


<style>
  @media (min-width: 768px) {
    .dataGrid {display: table; width:100%;}
    :global(.grid-header) {width:100%; display:table-row; vertical-align: middle; height:50px; border-top: 1px solid #dfe2ef; border-bottom: 1px solid #dfe2ef; background: #f7f8fa; color: #6a7286; font-size:14px; font-weight: bold;}
    :global(.grid-header .grid-column:first-child) {padding-left:20px;}
    :global(.grid-header .flex-column:last-child) {padding-right:20px;}
    :global(.grid-row) {width:100%; display:table-row;}
    :global(.grid-row:hover) {box-shadow: 0 0 26px -8px rgb(16 61 138 / 13%);}
    :global(.grid-row:nth-child(2n+1)) { background: #fcfcfc;}
    :global(.grid-row .grid-column:first-child) {padding-left:20px;}
    :global(.grid-row .grid-column:last-child) {padding-right:20px;}
    :global(.grid-row .grid-column.action) {padding-right:5px;}
    :global(.grid-column) {display:table-cell; padding: 17px 9px;}
    :global(.grid-row .grid-column) {border-bottom: 1px solid var(--border-color-light); vertical-align: top;}
    :global(.grid-header .grid-column) {padding: 0 9px; height: auto; vertical-align: middle;}
    :global(.grid-header .action) {width:5%; white-space: nowrap;}
    :global(.grid-row .action) {padding:0 5px; vertical-align: middle;}
  }

  @media (max-width: 767px) {
    :global(.grid-row) {background: white; border-radius: var(--border-radius); padding:20px; box-shadow: var(--shadow-m); position:relative; display:flex;}
    :global(.grid-row:not(:last-of-type)) {margin-bottom: 10px;}
    :global(.grid-column.title) {order:1;}
    :global(.grid-column:not(.title)) {order:2;}
    :global(.grid-column.action) {position:absolute; top:10px; right:10px;}
  }

</style>