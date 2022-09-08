<script lang="ts">
    import {device} from '../services/utilities/general'
    import Storage from '../services/utilities/storage'
    import {ModalCreate} from '../components/modals/modalHandler'
    import { onMount } from 'svelte';

    const storage = new Storage;

    onMount(async()=> {
        if ($device.mobile && !storage.getCookie("mobileMaint")) {
            tempShowMobileMaintaince();
        }
    });

    const tempShowMobileMaintaince = async () => {
        const modal = new ModalCreate;
        if (1 == 1) {
            modal.modalType = "Warning";
            modal.modalOpen = true
            modal.modalTitle = "Mobile Maintenance"
            modal.modalHTML = `App might be unstable during maintenance.<br/><b>It is recommended that you use desktop version instead.</b>`
            modal.modalActionText = "OK";
            modal.modalProps = { singleAction:true }
            modal.modalOnClose = ()=> {
                storage.setCookie("mobileMaint","1", 0.1)
            }
            modal.create();
        }
    }
</script>