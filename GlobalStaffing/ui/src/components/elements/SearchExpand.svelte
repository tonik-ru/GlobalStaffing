<!--
    BBA SearchExpand
    Developer: Kawsar Ahmed
    Example of use:
        <Search element="element id or class" child="child class name inside the parent" />

-->
<script lang="ts">
  import { SvgIcon, Input } from '../../services/elements';

  export let className = "";
  export let componentClass = "";
  export let element : string = '';
  export let child : string = ''; // child elements class name
  export let size : string = '';
  export let width : string = '50';

  let isSearching = false;
  let searchString = '';
  let recSearchTmr;
  let expandingSearch = false;
  let ref;

  const getElement = (idClass) => {
    return document.getElementById(idClass) || document.getElementsByClassName(idClass)[0];
    // need to fix for multiple parent 
  }

  const handleSearch = () => {
    clearTimeout(recSearchTmr);

    recSearchTmr = setTimeout( () => {
        isSearching = true;

        let _element = getElement(element),
        _child = _element && _element.querySelectorAll<HTMLElement>(`.${child}`);
        if (_child.length == 0) _child = _element && _element.querySelectorAll<HTMLElement>(`#${child}`);
        if (_child.length == 0) _child = _element && _element.querySelectorAll(`${child}`); // node type selected
        _child && _child.forEach( element => {
            if (element.textContent.toLowerCase().indexOf(searchString.toLowerCase()) >= 0){
                element.classList.remove("dn-i")
            }else{
                element.classList.add("dn-i")
            }
        });

        setTimeout(function () {
            isSearching = false;
        }, 150);
    }, 100);
  }

  const clearSearch = () => {
    searchString = '';
    handleSearch();
  }

  const expandSearch = () => {
    expandingSearch = true;
    ref && ref.focus();
  }

  const handleOnblur = () => {
    expandingSearch = false;
  }

</script>

<div class="bbSearch {className}" >
  <div class="p-r">
    <div class="input-group search {expandingSearch ? 'expanded' : ''}" style="{expandingSearch ? 'max-width:' + width : ''}%;">
      <div class="p-a z4 getter" on:click|preventDefault={expandSearch}> 
        <span class="p-a z4 translate-middle-y" style="top: 45%; margin-left: 11px;" >  
          {#if isSearching}
            <SvgIcon icon="animated-fixed-loader" fill="grey" className="svg-16" />
          {:else}
            <SvgIcon icon="search-find" fill="grey" className="svg-16" />
          {/if}
        </span>
      </div>
      <input type="text" bind:this={ref} class="form-control pl{expandingSearch ? '30' : '25'} round" on:blur={handleOnblur} bind:value={searchString} on:keyup="{handleSearch}" placeholder="Search..." autocomplete="off">
      <!-- <Input type="text" autoFocus={autoFocus} size={size} componentClass="pl30 round {componentClass}" bind:value={searchString} onKeyUp="{handleSearch}" placeholder="Search..." autocomplete="off" /> -->

    </div>

    {#if searchString != ''}
      <span class="p-a z3 translate-middle-y " style="right: 15px; top: 20px; cursor: pointer;" on:click={clearSearch}>
        <span class="bg-default p5 br-100 d-flex justify-content-center align-items-center">
          <SvgIcon icon="close" className="svg-10 p0 m0" />
        </span>
      </span>
    {/if}
  </div>
</div>

<style>
  .search {
      max-width: 3%;
      transition: all .8s ease;
      position:absolute;
      right: 20px;
  }
  .search.expanded {
      right: 0px;
  }

  .round {
    border-radius: 20px !important;
  }

  .getter{
    height: 36px;
    width: 37px;
    cursor: pointer;
}

</style>
