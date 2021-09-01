<script lang="ts">
	export let text: any = "";
    export let onclick: any = [];
    export let postURL : string = ""; // API URL where to submit serialized string after validating included form elements // checks automatically
    export let postForm : string = ""; // Either class name or ID to identify parent element of form elements // parses and validates automatically // if empty, logic will try to get it automatically for general cases
    export let kind:any = "primary";
    export let size:string = "";

    let postFormFunc : any = undefined;

    if (postURL != "") {
        postFormFunc = event => {
            let target = event.target;
            let parentForm = undefined;
            if (postForm == "") {
                if (target && target.closest(".OverlayBox").length > 0) parentForm = document.querySelector(".OverlayBox");
                else parentForm = target != undefined ? target.parentNode.parentNode : undefined;
            } else {
                parentForm = postForm.startsWith("#") ? document.querySelector(postForm) : document.querySelector("#"+postForm);
                if (parentForm == undefined) parentForm = postForm.startsWith(".") ? document.querySelector(postForm) : document.querySelector("."+postForm);
            }
            if (parentForm != undefined) {
                import('../../services/utilities/serialize').then(res => {
                    let ser = res.Serialize(parentForm);
                    if (!ser) {
                        parentForm.scrollIntoView({behavior: 'smooth'});
                    }
                    
                });
                //const { Serialize } = import('../services/utilities/general');

                // import(Serialize from '../services/utilities/general')
                // .then(obj => {

                // })
                // .catch(err => "<loading error, e.g. if no such module>")
                // //import {Serialize} from '../services/utilities/general';
            }
            
        }
    }

</script>

<button class="btn btn-{kind}{size!="" ? " btn-"+size : ""}" on:click|preventDefault={onclick} on:click|preventDefault={postFormFunc}>{text}</button>