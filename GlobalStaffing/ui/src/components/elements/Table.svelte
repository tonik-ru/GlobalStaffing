
<!--
    BBA Table
    Developer: Kawsar Ahmed
    Example of use:
        <Table search={true} id="accountsTable" >
          <thead slot="thead">
            <tr>
              <th>Name</th>
            </tr>
          </thead>
			
          <tbody slot="tbody">
            {#each sample_data as item}
              <tr class="gridRow">
                <td>{item.name}</td>
              </tr>
            {/each}
          </tbody>
        </Table>
-->
<script lang="ts">
  import {SvgIcon} from '../../services/elements';

  export let isTiny : boolean = false;
  export let search : boolean = false;
  export let id : string = '';
  export let className : string = '';

  let searchString = '';
  let isSearching = false;
  let recSearchTmr;


  function searchTable(){
    // console.log("searching table data", searchString)

    clearTimeout(recSearchTmr);
    recSearchTmr = setTimeout(function () {
        isSearching = true;

        var filter, table, tr, td, i, txtValue;
        filter = searchString.toUpperCase();
        table = document.getElementById(id);
        tr = table.querySelector("tbody").getElementsByTagName("tr");

        // Loop through all table rows, and hide those who don't match the search query
        for (i = 0; i < tr.length; i++) {
            td = tr[i].querySelectorAll("td");
            var found = false;
            tdsearch: for (let a = 0; a < td.length; a++) {
                if (td[a]) {
                    txtValue = td[a].textContent || td[a].innerText;
                    if (txtValue.toUpperCase().indexOf(filter) > -1) {
                        //tr[i].style.display = "";
                        found = true;
                        break tdsearch;
                    } else {
                        //tr[i].style.display = "none";
                        found = false;
                    }
                }
            }
            if (found) {
                tr[i].style.display = "";
            } else {
                tr[i].style.display = "none";
            }
        }
        setTimeout(function () {
            isSearching = false;
        }, 200);
    }, 250);
  }

  $: tableIsTiny = isTiny ? 'noAction styled tiny' : ''

</script>


<div class="grid_regular borderRadius shadow-normal">
  {#if search && id}
    <!-- id is mendatory for search feature -->
    <div class="recSearchWrp mt-4">
      <span>
        {#if isSearching} 
          <!-- this animated icon need to change -->
          <SvgIcon icon="animated-fixed-loader" fill="grey" className="svg-20" />
        {:else}
          <SvgIcon icon="search-find" fill="grey" className="svg-20" />
        {/if}
      </span>
      <input type="text" id="recSearchA" class="recSearch form-control" bind:value={searchString} on:keyup="{searchTable}" on:paste="{searchTable}" placeholder="Search..." autocomplete="off">
    </div>
  {/if}

  <table {id} class="cell-valignMiddle {tableIsTiny} {className}">
    <slot name="thead"></slot>

    <slot name="tbody"> </slot>
  </table>
</div>
