<!--
    BBA Color Circle (Color from text)
    Developer: Nate Fleimisch Bezlaj
    Example of use:
      <ColorCircle text={note.createBy} size={50}  />
-->
<script lang="ts">
  import { onMount } from "svelte";

  export let text: string = "";
  export let className: string = ""
  export let size:number = 55;

  let color:string = undefined;
  let initials:string = "";
  onMount(()=> {
    if (text) {
      color = intToRGB(hashCode(text));
      initials = handleInitials(text)
    }
  });

  const handleInitials = (text) => {
    let init = "";
    if (text.split(" ").length > 1) {
      init = text.split(" ")[0].substring(0,1);
      init += text.split(" ")[1].substring(0,1);
    } else {
      init = text.substring(0,1)
      init += text.substring(1,2)
    }
    // Dim Initials As String = ""
    //     If name.Split(" ").Length > 1 Then
    //         Initials &= Left(Split(name, " ")(0), 1)
    //         Initials &= Left(Split(name, " ")(1), 1)
    //     Else
    //         Initials &= Left(Split(name, " ")(0), 1)
    //         Initials &= Split(name, " ")(0).Substring(1, 1)
    //     End If

    return init.toUpperCase(); 
  }

  function componentToHex(c) {
    let hex = c.toString(16);
    return hex.length == 1 ? "0" + hex : hex;
  }

  function hexToRgb(hex) {
    let result = /^#?([a-f\d]{2})([a-f\d]{2})([a-f\d]{2})$/i.exec(hex);
    return result
      ? {
          r: parseInt(result[1], 16),
          g: parseInt(result[2], 16),
          b: parseInt(result[3], 16),
        }
      : null;
  }

  function rgbToHex(r, g, b) {
    return componentToHex(r) + componentToHex(g) + componentToHex(b);
  }

  function luminanace(r, g, b) {
    let a = [r, g, b].map(function (v) {
      v /= 255;
      return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4);
    });
    return a[0] * 0.2126 + a[1] * 0.7152 + a[2] * 0.0722;
  }

  function checkContrast(rgb2) {
    let lum:any = luminanace(rgb2[0], rgb2[1], rgb2[2]);
    let brightest:any = Math.max(1, lum);
    let darkest:any = Math.min(1, lum);
    return (brightest + 0.05) / (darkest + 0.05) >= 3;
  }

  function hashCode(str) {
    let hash = 0;
    for (let i = 0; i < str.length; i++) {
      hash = str.charCodeAt(i) + ((hash << 5) - hash);
    }
    return hash;
  }

  function adjustContrast(value) {
    let r:number = value[0];
    let g:number = value[1];
    let b:number = value[2];
    let newColor = [
      r !== 0 ? parseInt(String(r / 1.05), 10) : r,
      g !== 0 ? parseInt(String(g / 1.05), 10) : g,
      b,
    ];

    if (checkContrast(newColor)) {
      return rgbToHex(newColor[0], newColor[1], newColor[2]);
    } else {
      return adjustContrast(newColor);
    }
  }

  function intToRGB(i) {
    let c = (i & 0x00ffffff).toString(16).toUpperCase();
    let color = "00000".substring(0, 6 - c.length) + c;
    let rgb = hexToRgb(color);
    let rgbArray:any = [rgb.r, rgb.g, rgb.b];

    if (!checkContrast(rgbArray)) {
      color = adjustContrast(rgbArray);
    }

    return "#" + color;
  }
</script>

<div class="bbCC d-flex align-items-center justify-content-center br-100 lh-1 {className}" style="border-color:{color} !important; width:{size}px; height:{size}px; color:{color} !important; font-size:{size/2.7}px">
    {#if initials}
    {initials}
    {:else}
    {text}
    {/if}
</div>

<style>
  .bbCC {border:3px solid transparent; font-weight:600;}
</style>
