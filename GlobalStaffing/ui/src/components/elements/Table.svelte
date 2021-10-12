
<!--
    BBA Table
    Developer: Kawsar Ahmed
    Example of use:
      	let row = []; //for referencing rows

        <Table search={true} id="accountsTable" mobHead={ ['Address'] } let:gridToggleRow={gridToggleRow}>
          <thead>
            <tr>
              <th>Name</th>          
    					<th class="d-none d-lg-table-cell">Address</th>
            </tr>
          </thead>
			
          <tbody>
            {#each sample_data as item, index}
              <tr class="gridRow" bind:this={row[index]} on:click|preventDefault={() => gridToggleRow(row[index])}>
                <td>{item.name}</td>
                <td class="d-none d-lg-table-cell">{item.address}</td>
              </tr>
            {/each}
          </tbody>
        </Table>
-->
<script lang="ts">
  import { onDestroy } from 'svelte';

  import {SvgIcon} from '../../services/elements';
  import { isMobile } from '../../services/tools';

  export let tiny : boolean = false;
  export let search : boolean = false;
  export let id : string = '';
  export let className : string = '';
  export let mobHead = []; // column name those are hidden on mobile

  let searchString = '';
  let isSearching = false;
  let recSearchTmr;
  let isToggled = false;

  onDestroy(()=> {
   
  })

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

  function gridToggleRow(row) {
    if (isMobile && row) {
        console.log("is mobile")

        let tbl = row.closest("table");

        if (row.classList.contains("gridRowToggled")) {
            row.classList.remove("gridRowToggled");
            tbl.classList.remove("tbl_row_focused");

            if (document.getElementById('tempTR')) {
                document.getElementById('tempTR').remove();
            }
        } else {
            let hid = tbl.querySelector("thead > tr").getElementsByTagName('th');

            let thCount = 0;
            for (let item of hid) {
                if (!item.classList.contains('d-none')) { // checking via class, which should be visible or hidden
                    thCount++;
                }
            }
            tbl.querySelector("tr").classList.remove("gridRowToggled");
            if (document.getElementById('tempTR')) {
                document.getElementById('tempTR').remove();
            }

            row.classList.add("gridRowToggled");
            tbl.classList.add("tbl_row_focused");
            let con = "<table class='grid_extraFieldsWrap'>";
            let index = 0;

            for (let item of hid) {
                if (item.classList.contains('d-none')) {
                    con += "<tr class='grid_extra_line'>";
                    con += "<td><b>" + item.textContent + ": </b></td>";
                    con += "<td><span>" + row.cells[index].textContent + "</span></td>";
                    con += "</tr>";
                }
                index++;
            }

            con += "</table>";
            let htmlDOM = '<tr class="tempTR" id="tempTR"> <td colspan="' + thCount + '">' + con + '</td> </tr>';
            row.insertAdjacentHTML('afterend', htmlDOM);
        }
    }
  }

  function mobGridToggleRow(row) {
    if (isMobile && row) {
      isToggled = !isToggled;
      
        if(isToggled){
          row.classList.add("gridRowToggled");
          let thCount = mobHead.length;
          let hid = row.querySelectorAll('td');
          let con = "<table class='grid_extraFieldsWrap'>";
          let index = 0, headIndex = 0;

          for (let item of hid) {
              if(hid[index].classList.contains('d-none')){
                con += "<tr class='grid_extra_line'>";
                con += "<td><b>" + mobHead[headIndex] + ": </b></td>";
                con += "<td><span>" + row.cells[index].textContent + "</span></td>";
                con += "</tr>";
                headIndex++;
              }
              index++;
          }

          con += "</table>";
          let htmlDOM = '<tr class="tempTR" id="tempTR"> <td colspan="' + thCount + '">' + con + '</td> </tr>';
          row.insertAdjacentHTML('afterend', htmlDOM);
        }else{
          row.classList.remove("gridRowToggled");
          if (document.getElementById('tempTR')) {
              document.getElementById('tempTR').remove();
          }
        }
      }
  }

  $: tableIsTiny = tiny ? 'noAction tiny' : ''

</script>



{#if search && id}
  <!-- id is mendatory for search feature -->
  <div class="recSearchWrp mt-4">
    <span>
      {#if isSearching}
        <SvgIcon icon="animated-fixed-loader" fill="grey" className="svg-16" />
      {:else}
        <SvgIcon icon="search-find" fill="grey" className="svg-16" />
      {/if}
    </span>
    <input type="text" id="recSearchA" class="recSearch form-control" bind:value={searchString} on:keyup="{searchTable}" on:paste="{searchTable}" placeholder="Search..." autocomplete="off">
  </div>
{/if}

<table {id} class="cell-valignMiddle {tableIsTiny} {className} styled {isToggled ? 'tbl_row_focused' : ''}" >
  <slot {gridToggleRow} {mobGridToggleRow}/>
</table>

