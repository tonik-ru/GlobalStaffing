import { writable, get, derived } from 'svelte/store';
import fetch from '../../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore } from '../../../services/utilities/stores';
import { removeItemFromArray } from '../../../services/utilities/general';

import { ModalCreate } from '../../modals/modalHandler';

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate;

const MinersMethods = {
    ui: {
        checkedRows: [],
        activeRows : []
    },
    miners: {
        // data: {
        //     assets: [],
        //     nfts: []
        // },
        edit: {
            edit: false,
            editTags: false,
            data: undefined,
            newImages: []
        }
    },
    search: {
        userTags: [],
        tags: [],
        categories: [
            { text:"Name", value: 1 },
            { text:"Output TH", value: 2, },
            { text:"Address", value: 3 },
            { text:"IP", value: 4 },
            { text:"Internal Name", value: 5 }
        ],
        apiParameters: {
            searchID: undefined,
            searchType: 0,
            searchPhrase: "",
            tagIDs: [],
            logicalOperator: 2, // [And] = 1 [Or] = 2 [Not] = 3
            locations: [],
            brands: [],
            models: [],
            clients: [],
            activeStatus: [],
            sortColumn: 0,
            sortDecending: true,
            itemPerPage: 300,
            pageNumber: undefined

            
        },
        apiResponse : undefined
    }
}
export const MinersInterface = writable(clone(MinersMethods));

export const AssetsData = writable({});
export const Assets = writable([]);
export const NFTs = writable([]);

export class Miners {

    handleAPIResponse = async (detail) => {
        await this.spreadAPIData(detail.detail);
    }

    spreadAPIData = async (response) => {
        if (!response) return;
        Assets.update(value => value = response.assets);
        NFTs.update(value => value = response.nfts);
        delete response["assets"];
        delete response["nfts"];
        AssetsData.update(value => value = response);
    }

    loadAssets = async (refresh = false) => {
        let _MinersInterface = get(MinersInterface);
        // let passOBJ = {};
        // passOBJ["searchID"] = _MinersInterface.search.apiParameters.searchID;
        // passOBJ["itemPerPage"] = 299;

        const response = await fetch.POSTJSON("getNFTAsset", { ..._MinersInterface.search.apiParameters, refresh });
        if (response.ok) {
            let res = await response.json();
            _MinersInterface.search.apiParameters.searchID = res.searchID;
            // res.assets = [...res.assets, ...res.assets, ...res.assets]
            console.log(res.assets.length);

            _MinersInterface.ui.checkedRows = res.assets.map(item => Object.assign({ id: item["id"], checked: false })); // necessary for svelte value bind to work!
            
            let activeIDs: Array<number> = _MinersInterface.ui.activeRows;
            if (activeIDs.length) {
                for (let id of activeIDs) {
                    let assetIndex = res.assets.findIndex(item => item.id == id);
                    if (assetIndex < 0) continue;
                    res.assets[assetIndex].ui_active = true;
                    res.assets[assetIndex].owners = this.getOwners(res.nfts,res.assets,assetIndex)
                }
                this.handleActiveRowWidth();
            }

            await this.spreadAPIData(res);
            multiUpdateStore.store = MinersInterface;
            multiUpdateStore.set = [
                {object:"ui.checkedRows", value : _MinersInterface.ui.checkedRows},
                {object: "search.tags", value : res.searchTags},
                {object: "search.apiParameters", value: _MinersInterface.search.apiParameters}
            ];
            multiUpdateStore.update();

        }

        await this.loadUserTags();
    }

    editMiner = async (miner) => {
        let minerEdit = {
            edit: true,
            data: miner
        }
        multiUpdateStore.store = MinersInterface;
        multiUpdateStore.set = [
            {object: "miners", key:"edit", value: minerEdit}
        ];
        multiUpdateStore.update();
    }

    editMinerTags = async (miner) => {
        let minerEdit = {
            editTags: true,
            data: miner
        }
        multiUpdateStore.store = MinersInterface;
        multiUpdateStore.set = [
            {object: "miners", key:"edit", value: minerEdit}
        ];
        multiUpdateStore.update();
    }

    saveMiner = async () => {
        const _MinersInterface = get(MinersInterface);

        let images = _MinersInterface.miners.edit.newImages;
        let imagesData = undefined
        if (images && images.length > 0) {
            imagesData = [];
            for (let i of images) {
                let img = i.blob.split(",")[1];
                imagesData.push(encodeURIComponent(img))
            }
        }

        const response = await fetch.POSTJSON("saveNFTAsset", { assets: [{ ..._MinersInterface.miners.edit.data, imagesData, status: 3 }] });
        if (response.ok) {
             let minerEdit = {
                edit: false,
                data: undefined
            }
            multiUpdateStore.store = MinersInterface;
            multiUpdateStore.set = [
                {object: "miners", key:"edit", value: minerEdit}
            ];
            multiUpdateStore.update();

            modal.modalType = "success"
            modal.modalTitle = "Worker Updated"
            modal.modalOpen = true
            modal.create();

            await this.loadAssets(true);

        }
    }

    assignTags = async() => {
        const _MinersInterface = get(MinersInterface);
        const response = await fetch.POSTJSON("saveNFTAsset", { assets: [{ ..._MinersInterface.miners.edit.data, status: 3 }] });
        if (response.ok) {
             let minerEdit = {
                edit: false,
                data: undefined
            }
            multiUpdateStore.store = MinersInterface;
            multiUpdateStore.set = [
                {object: "miners", key:"edit", value: minerEdit}
            ];
            multiUpdateStore.update();
            modal.modalType = "success"
            modal.modalTitle = "Tags Assigned"
            modal.modalOpen = true
            modal.create();

            await this.loadAssets(true);
        }
    }

    loadUserTags = async () => {

        const tags = await fetch.POSTJSONSILENT("getNFTAssetTags", {});
        if (tags.ok) {
            let resTags = await tags.json();
            updateStore.store = MinersInterface;
            updateStore.object = "search.userTags"
            updateStore.value = resTags;
            updateStore.update();
            // this.loadedTags = clone(resTags)
            return resTags;
        }
    }

    addNewTag = async (tag, emoji, color, dueDate) => {
        if (!tag) return;
        const _MinersInterface = get(MinersInterface);
        // let existingTags = _MinersInterface.miners.tags;
        // if (existingTags.filter(t => t === tag).length > 0) return;
        let newTag = {id:-1, tag: tag, icon: emoji, color: color, dueDate,  status: 2};

        const tags = await fetch.POSTJSON("saveNFTAssetTag", newTag);
        if (tags.ok) {
            await this.loadUserTags();
        }
    }

    deleteTag = async tag => {
        let deleteTag = {ID:tag.ID, Value:"", status: 4};
        const tags = await fetch.POSTJSON("saveNFTAssetTag", deleteTag);
        if (tags.ok) {
            await this.loadUserTags();
        }
    }

    updateTag = async tag => {
        if (!tag) return;

        let updateTag = { ...tag, status: 3 };
        const tags = await fetch.POSTJSON("saveNFTAssetTag", updateTag);
        if (tags.ok) 
            await this.loadUserTags();
    }

    getOwners = (nfts, assets, assetIndex) => {
        let ownersArray = [];
        let nftOwners: any = nfts.filter(nft => nft.id == assets[assetIndex].nftID);
        assets[assetIndex].owners = [];
        if (nftOwners.length > 0 && nftOwners[0].owners && nftOwners[0].owners.length > 0) {
            assets[assetIndex].owners = nftOwners[0].owners;
            ownersArray= assets[assetIndex].owners
        }
        return ownersArray;
    }

    showDetails = async (index, id) => {
        
        const _MinersInterface = get(MinersInterface);
        const _Assets = get(Assets);
        const _NFTs = get(NFTs);
        // if (!_MinersInterface.miners.data) return;
        _Assets[index].ui_active = !_Assets[index].ui_active;
        if (_Assets[index].ui_active) {
            _MinersInterface.ui.activeRows.push(id);
            _Assets[index].owners = this.getOwners(_NFTs, _Assets, index)
        } else {
            _MinersInterface.ui.activeRows = removeItemFromArray(_MinersInterface.ui.activeRows, id)
        }

        Assets.update(value => value = _Assets)

        multiUpdateStore.store = MinersInterface;
        multiUpdateStore.set = [
            // {object: "miners.data.assets", value: assets},
            {object: "ui.activeRows", value: _MinersInterface.ui.activeRows},
        ];
        multiUpdateStore.update();

        this.handleActiveRowWidth();

        // const _MinersInterface = get(MinersInterface);
        // if (!_MinersInterface.miners.data) return;
        // let assets = _MinersInterface.miners.data.assets;
        // assets[index].ui_active = !assets[index].ui_active;
        // if (assets[index].ui_active) {
        //     _MinersInterface.ui.activeRows.push(id);
        //     assets[index].owners = this.getOwners(_MinersInterface.miners.data.nfts,assets,index )
        // } else {
        //     _MinersInterface.ui.activeRows = removeItemFromArray(_MinersInterface.ui.activeRows, id)
        // }
        // multiUpdateStore.store = MinersInterface;
        // multiUpdateStore.set = [
        //     {object: "miners.data.assets", value: assets},
        //     {object: "ui.activeRows", value: _MinersInterface.ui.activeRows},
        // ];
        // multiUpdateStore.update();

        // this.handleActiveRowWidth();
        
    }

    harwTmr;
    handleActiveRowWidth = (resize?) => {
        let grid = document.getElementById('workersGrid');
            if (!grid) return;
			let gridWidth = grid.clientWidth;
            let tempTRs: any = grid.querySelectorAll('.g-r-active-temp-content');
			for (let i of tempTRs) {
				i.style.width = gridWidth + 'px';
        }
        return
		clearTimeout(this.harwTmr);
		this.harwTmr = setTimeout(() => {
            let grid = document.getElementById('workersGrid');
            if (!grid) return;
			let gridWidth = grid.clientWidth;
            let tempTRs: any = grid.querySelectorAll('.g-r-active-temp-content');
			for (let i of tempTRs) {
				i.style.width = gridWidth + 'px';
			}
		}, resize ? 80 : 0);
	};

    checkAllRows = checked => {
        const _MinersInterface = get(MinersInterface);
        let checkboxes: any = _MinersInterface.ui.checkedRows;
        let newArray = checkboxes.map(item => Object.assign({ id: item["id"], checked: checked }));
        updateStore.store = MinersInterface
        updateStore.object = "ui"
        updateStore.key = "checkedRows"
        updateStore.value = newArray
        updateStore.update();
    }
   
}