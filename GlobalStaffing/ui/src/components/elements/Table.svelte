
<!--
    BBA Table
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Table 
          tHead={ [ {title: 'Name', className: ''}, {title: 'Address', className: ''}, ] } 
          data={[ {id: 1, name: 'John', address: 'London'} ]}
          hasAction={true}
        />
-->
<script lang="ts">
  import {Context, SvgIcon} from '../../services/elements';

  export let isTiny : boolean = false;
  export let tHead : Array<object> = []; // [ {title: 'One', className: "w40 mw100"}, {title: 'Two', className: "d-none"} ]
  export let data : Array<object> = [];
  export let hasAction : boolean = false;
  export let hasSearchOption : boolean = false;

  // mapping column orientation
  function getColumns(){
    return tHead.map( item => {
      return item['title'] && item['title'].toLowerCase()
    })
  }

  function searchTable(){
    console.log("searching table data")
  }

  $: columns = getColumns()
  $: tableIsTiny = isTiny ? 'noAction styled tiny' : ''
  //TODO valueTransformer, ColumnTransformer
  
</script>


<div class="grid_regular borderRadius shadow-normal">
  <div class="recSearchWrp mt-4">
    <span>
      <SvgIcon icon="search-find" fill="grey" style="height: 20px; width: 20px;" />
    </span>
    <input type="text" id="recSearchA" class="recSearch form-control" on:keyup="{searchTable}" on:paste="{searchTable}" placeholder="Search..." autocomplete="off">
  </div>

  <table class="cell-valignMiddle {tableIsTiny}">
    <thead>
      <tr>
        {#if tHead}
          {#each tHead as hItem }
            <th class="{hItem['className']}">{hItem['title']}</th>
          {/each}
          {#if hasAction}
            <th class="action"></th>
          {/if}
        {/if}
      </tr>
    </thead>

    <tbody>
      {#if data}
        {#each data as item}
          <tr class="gridRow">
            <!-- looping as the columns orientation, so we can place column as we want -->
            {#each columns as column} 
              <td>{item[column] || ''}</td>
            {/each}
            {#if hasAction}
              <td class="action">
                <Context items={[ //TODO fix onClick
                  {text: "Edit", value: item['id'] },
                  {text: "Remove", value: item['id']  }
                ]}/>
              </td>
            {/if}
          </tr>
        {/each}
      {/if}
    </tbody>

  </table>
</div>
  
