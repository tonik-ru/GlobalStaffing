<!--
    BBA Search
    Developer: Kawsar Ahmed
    Example of use:
        <Search element="element id or class" child="child class name inside the parent" />

-->
<script lang="ts">
  import { SvgIcon, Input } from '../../services/elements';
 
  export let element : string = '';
  export let child : string = ''; // child elements class name

  let isSearching = false;
  let searchString = '';
  let recSearchTmr;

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
        _child && _child.forEach( element => {
            if (element.textContent.toLowerCase().indexOf(searchString.toLowerCase()) >= 0){
                element.style.display = '';
            }else{
                element.style.display = 'none'
            }
        });

        setTimeout(function () {
            isSearching = false;
        }, 200);
    }, 250);
  }

</script>

<div class="bbSearch">
  <div class="searchIcon">
    {#if isSearching}
      <SvgIcon icon="animated-fixed-loader" fill="grey" className="svg-16" />
    {:else}
      <SvgIcon icon="search-find" fill="grey" className="svg-16" />
    {/if}
  </div>
  
  <Input type="text" id="recSearchA" componentClass="pl30"  bind:value={searchString} onKeyUp="{handleSearch}" placeholder="Search..." autocomplete="off" />

</div>

<style>
  .searchIcon {
    position: absolute;
    top: 7px;
    margin-left: 10px;
  }
</style>
