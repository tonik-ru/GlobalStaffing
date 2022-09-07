import { writable, get, derived } from 'svelte/store';
import fetch from '../../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore, accountInformation, allTokens, accounts } from '../../../services/utilities/stores';
import { removeItemFromArray, generatePDFfromBlob, generateCSVFile, generateExcelFile } from '../../../services/utilities/general';
import { URLParams } from '../../../services/utilities/urls';
import { getAccounts } from '../../Dashboard/services';
import Papa from 'papaparse'

import { ModalCreate } from '../../modals/modalHandler';
import { resolve } from '@sentry/utils';

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate;
const _accounts = await getAccounts();

const MinersMethods = {
	ui: {
		checkedRows: [],
        activeRows: [],
        bulkAssignTagTab: undefined,
        techMode : true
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
            existingImages: [],
            newImages: [],
            removedImages: [],
            bulk: false,
            bulkAssignedTags: [],
		},
		history: {
			open: false,
			data: [],
            tasks: [],
            tickets: [],
        },
        owner: {
            edit:false,
            customerID: undefined,
            nftID: undefined,
            listOfAllCustomers : [],
            affectedAssets : []
        },
        stats: {
            open: false,
            assetIDs: [],
            type: 1,
            data: undefined
        }
	},
	search: {
		userTags: [],
		tags: [],
		categories: [
			{ text: 'Name', value: 1 },
			{ text: 'Output TH', value: 2 },
			{ text: 'Address', value: 3 },
			{ text: 'IP', value: 4 },
			{ text: 'Internal Name', value: 5 },
			{ text: 'Serial Number', value: 9 },
		],
		apiParameters: {
			searchID: undefined,
			searchType: 0,
			searchPhrase: '',
			tagIDs: [],
			logicalOperator: 2, // [And] = 1 [Or] = 2 [Not] = 3
			locations: [],
			brands: [],
			models: [],
			clients: [],
            activeStatus: [],
            taskState: 0,
			sortColumn: 0,
			sortDecending: true,
			itemPerPage: 10000,
			pageNumber: undefined,
			lockState: 0, // NotLocked = 1  LockedByMe = 2  LockedByAny = 3  LockedByNotMe = 4
		},
		apiResponse: undefined,
    },
    csv: {
        files: undefined
    },
    asana: {
        open: false,
        data: [],
        projects: [],
        apiParameters: {
            assetIDs: [],
            departmentID: undefined,
            projectID: undefined,
            userID: undefined,
            dueDate: undefined,
            title: "",
            description: ""
        }, 
        fields: [],
        departmentUsers: [],
        dataReady: false,
    }
};


export const MinersInterface = writable(clone(MinersMethods));

export const AssetsData = writable({});
export const Assets = writable([]);
export const NFTs = writable([]);

export class Miners {

    setURL = async () => {
        let _MinersInterface = get(MinersInterface);

        let _URLParams = new URLParams;

        _URLParams.set("brands", _MinersInterface.search.apiParameters.brands);
        _URLParams.set("models", _MinersInterface.search.apiParameters.models);
        _URLParams.set("locations", _MinersInterface.search.apiParameters.locations);
        _URLParams.set("clients", _MinersInterface.search.apiParameters.clients);
        _URLParams.set("activeStatus", _MinersInterface.search.apiParameters.activeStatus);
        _URLParams.set("lockState", _MinersInterface.search.apiParameters.lockState);
        _URLParams.set("tagIDs", _MinersInterface.search.apiParameters.tagIDs);
        _URLParams.set("searchPhrase", _MinersInterface.search.apiParameters.searchPhrase);
        _URLParams.set("searchType", _MinersInterface.search.apiParameters.searchType);
        _URLParams.set("taskState", _MinersInterface.search.apiParameters.taskState);
        _URLParams.push();
    }

    getURL = async () => {
        let _MinersInterface = get(MinersInterface);

        let _URLParams = new URLParams;
        let params = _URLParams.entries();
        if (params.length) {
            for (let param of params) {
                let filters = _MinersInterface.search.apiParameters[Object.keys(param)[0]];
                let parameters = Array.isArray(param) ? param.length == 1 && param[0].indexOf(",") > -1 ? param[0].split(",") : param : typeof param === "object" ? param[Object.keys(param)[0]] : param;
                if (typeof parameters === "string" && parameters.indexOf(",") > -1) parameters = parameters.split(",") // converts array's or objects value with commas into array
                if (Array.isArray(filters)) {
                    if (filters.length) {
                        filters.push(parameters);
                    } else {
                        filters = Array.isArray(parameters) ? parameters : [parameters]
                    }
                } else if ((typeof filters == "string" || typeof filters == "number") && typeof parameters === "string") {
                    filters = parameters
                }
    
                _MinersInterface.search.apiParameters[Object.keys(param)[0]] = filters;
            }
        } else {
            let _MinersMethods = clone(MinersMethods);
            _MinersInterface.search.apiParameters = _MinersMethods.search.apiParameters;
        }

        multiUpdateStore.store = MinersInterface;
        multiUpdateStore.set = [
            { object: "search.apiParameters", value: _MinersInterface.search.apiParameters }
        ];
        multiUpdateStore.update();
    }

    clearFilters = () => {
        const _MinersMethods = clone(MinersMethods);
        const _MinersInterface = get(MinersInterface);
        _MinersMethods.search.apiParameters.searchID = _MinersInterface.search.apiParameters.searchID;
        
        multiUpdateStore.store = MinersInterface;
        multiUpdateStore.set = [
            { object: "search.apiParameters", value: _MinersMethods.search.apiParameters }
        ];
        multiUpdateStore.update();
        this.setURL();
        this.loadAssets();
    }

    handleAPIResponse = async (detail) => {
        this.setURL();
        await this.spreadAPIData(detail.detail);
    };

    spreadAPIData = async (response) => {
        if (!response) return;
        /* testing if this is ok with performance */
        if (response.assets && response.assets.length) {
            let nftsByID = Object.assign({}, ...response.nfts.map((x) => ({ [x.id]: x })));
            for (let asset of response.assets) {
                let nft = nftsByID[asset.nftID];
                if (nft) {
                    asset["_location"] = nft.location;
                    asset["_owners"] = nft.owners;
                }
            }
        }
        /* testing if this is ok with performance */

        Assets.update((value) => (value = response.assets));
        
        let _MinersInterface = get(MinersInterface);
        await this.reinitCheckedRows();

        _MinersInterface.search.apiParameters.searchID = response.searchID;

        let activeIDs: Array<number> = _MinersInterface.ui.activeRows;
        if (activeIDs.length) {
            for (let id of activeIDs) {
                let assetIndex = response.assets.findIndex((item) => item.id == id);
                if (assetIndex < 0) continue;
                response.assets[assetIndex].ui_active = true;
                response.assets[assetIndex].owners = this.getOwners(response.nfts, response.assets, assetIndex);
            }
            this.handleActiveRowWidth();
        }

        multiUpdateStore.store = MinersInterface;
        multiUpdateStore.set = [
            // { object: 'ui.checkedRows', value: _MinersInterface.ui.checkedRows },
            { object: 'search.tags', value: response.searchTags },
            { object: 'search.apiParameters', value: _MinersInterface.search.apiParameters },
        ];
        multiUpdateStore.update();

        NFTs.update((value) => (value = response.nfts));
        delete response['assets'];
        delete response['nfts'];
        AssetsData.update((value) => (value = response));
    };

    loadAssets = async (refresh = false) => {
        let _MinersInterface = get(MinersInterface);
        
        const response = await fetch.POSTJSON('getNFTAsset', { ..._MinersInterface.search.apiParameters, refresh });
        if (response.ok) {
            let res = await response.json();
            await this.spreadAPIData(res);

            this.setURL();
        }

        await this.loadUserTags();
    };

    reinitCheckedRows = async () => {
        let _MinersInterface = get(MinersInterface);
        let _Assets = get(Assets);
        let checkedRows = _MinersInterface.ui.checkedRows.filter(i => i.checked);
        let checkedRowsIDs = Array.from(checkedRows, i => i.id);
        _MinersInterface.ui.checkedRows = _Assets.map((item) => Object.assign({ id: item['id'], checked: checkedRowsIDs.includes(item['id']) ? true : false, lock: item["lock"], nftID:item["nftID"] })); // necessary for svelte value bind to work!

        multiUpdateStore.store = MinersInterface;
        multiUpdateStore.set = [
            { object: 'ui.checkedRows', value: _MinersInterface.ui.checkedRows },
        ];
        multiUpdateStore.update();
        
        return _MinersInterface.ui.checkedRows;

    }

    editMiner = async (asset) => {
        await this.considerLocking(asset.id);

        let existingImages = asset.images.map(i => i.filename);

		let minerEdit = {
			edit: true,
            data: asset,
            existingImages: existingImages,
            removedImages: [],
            bulk: false
		};
		multiUpdateStore.store = MinersInterface;
        multiUpdateStore.set = [
            { object: 'miners.edit', value: minerEdit }
        ];
        multiUpdateStore.update();

        
    };
    
    editMinerBulk = async () => {
        await this.considerLocking();

        let minerEdit = {
			edit: true,
            data: {},
            bulk: true,
		};
		multiUpdateStore.store = MinersInterface;
		multiUpdateStore.set = [{ object: 'miners.edit', value: minerEdit }];
        multiUpdateStore.update();
    }

    editMinerTags = async (asset) => {
        await this.considerLocking(asset.id);

		let minerEdit = {
			editTags: true,
            data: clone(asset),
            bulk:false
		};
		multiUpdateStore.store = MinersInterface;
		multiUpdateStore.set = [{ object: 'miners.edit', value: minerEdit }];
        multiUpdateStore.update();
	};

    editMinerTagsBulk = async () => {
        await this.considerLocking();

        let assets = await this.getBulkAssets();
        let combinedTags = []
        assets.forEach(asset => {
            combinedTags.push(...asset.tags);
        })
        let minerEdit = {
			editTags: true,
            data: clone(combinedTags),
            bulk:true
		};
		multiUpdateStore.store = MinersInterface;
		multiUpdateStore.set = [{ object: 'miners.edit', value: minerEdit }];
        multiUpdateStore.update();
    }

    getBulkAssets = async () => {
        const _Assets = get(Assets);
        const _MinersInterface = get(MinersInterface);
        let selectedAssets = _MinersInterface.ui.checkedRows.filter(a => a.checked === true);
        let selectedAssetsIDs = Array.from(selectedAssets, i => i.id);
        return selectedAssets = _Assets.filter(i => selectedAssetsIDs.includes(i.id));
    }

	saveMiner = async (bulk = false) => {
		const _MinersInterface = get(MinersInterface);

        let imagesData = undefined
        let assets = []
        if (!bulk) {
            assets = _MinersInterface.miners.edit.data;
            let images = _MinersInterface.miners.edit.newImages;
            imagesData = undefined;
            if (images && images.length > 0) {
                imagesData = [];
                for (let i of images) {
                    let img = i.blob.split(',')[1];
                    imagesData.push(encodeURIComponent(img));
                }
            }
            if (_MinersInterface.miners.edit.removedImages.length) {
                for (let image of assets["images"]) {
                    if (_MinersInterface.miners.edit.removedImages.includes(image.filename)) {
                        image["status"] = 4;
                    }
                }
            }
        } else {
            let selectedAssets = await this.getBulkAssets();
            let newAssetsData = []
            for (let asset of selectedAssets) {
                newAssetsData.push({ ...asset,  ..._MinersInterface.miners.edit.data, status: 3 })
            }
            assets = newAssetsData;
        }
        
        const response = await fetch.POSTJSON('saveNFTAsset', { assets: bulk ? assets : [{ ...assets, imagesData, status: 3 }] });
        if (response.ok) {
            await this.loadAssets(true);
            await this.considerUnlocking();
            
			let minerEdit = {
				edit: false,
                data: undefined,
                bulk:false
			};
			multiUpdateStore.store = MinersInterface;
			multiUpdateStore.set = [{ object: 'miners', key: 'edit', value: minerEdit }];
			multiUpdateStore.update();

			modal.modalType = 'success';
			modal.modalTitle = 'Worker Updated';
			modal.modalOpen = true;
            modal.create();  
		}
	};

    assignTags = async (bulk = false) => {
        const _MinersInterface = get(MinersInterface);
        let passObj = []
        if (bulk) {
            let selectedAssets = await this.getBulkAssets();
            let keptTags = _MinersInterface.miners.edit.data;
            let keptTagsIDs = keptTags.map(i => i.id);

            for (let asset of selectedAssets) {
                // remove tags
                let aTags = [];
                for (let tag of asset.tags) {
                    // keep only tags that were not removed (remove tags)
                    if (keptTagsIDs.length) {
                        if (keptTagsIDs.includes(tag.id)) {
                            aTags.push(tag)
                        }
                    }
                }
                asset.tags = aTags;

                // assign tag
                let currentTagsIDs = asset.tags.map(i => i.id);
                for (let newTag of _MinersInterface.miners.edit.bulkAssignedTags) {
                    if (currentTagsIDs.length && currentTagsIDs.includes(newTag.id)) continue;
                    asset.tags.push(newTag)
                }
                
                asset["forceSaveTags"] = true;
            }

            passObj = selectedAssets;

            
        } else {
            passObj = [{ ..._MinersInterface.miners.edit.data, forceSaveTags: true }]
        }
		const response = await fetch.POSTJSON('saveNFTAsset', { assets: passObj });
		if (response.ok) {
			let minerEdit = {
				edit: false,
				data: undefined,
			};
			multiUpdateStore.store = MinersInterface;
			multiUpdateStore.set = [{ object: 'miners', key: 'edit', value: minerEdit }];
			multiUpdateStore.update();
			// modal.modalType = 'success';
			// modal.modalTitle = 'Tags Assigned';
			// modal.modalOpen = true;
			// modal.create();

			await this.loadAssets(true);
		}
	};

	loadUserTags = async () => {
		const tags = await fetch.POSTJSONSILENT('getNFTAssetTags', {});
		if (tags.ok) {
            let resTags = await tags.json();

			updateStore.store = MinersInterface;
			updateStore.object = 'search.userTags';
			updateStore.value = resTags;
			updateStore.update();
			return resTags;
		}
	};

	addNewTag = async (tag, emoji, color, dueDate) => {
		if (!tag) return;
		const _MinersInterface = get(MinersInterface);
		// let existingTags = _MinersInterface.miners.tags;
		// if (existingTags.filter(t => t === tag).length > 0) return;
		let newTag = { id: -1, tag: tag, icon: emoji, color: color, dueDate, status: 2 };

		const tags = await fetch.POSTJSON('saveNFTAssetTag', newTag);
		if (tags.ok) {
			await this.loadUserTags();
		}
	};

	deleteTag = async (tag) => {
		let deleteTag = { ID: tag.id, Value: '', status: 4 };
		const tags = await fetch.POSTJSON('saveNFTAssetTag', deleteTag);
		if (tags.ok) {
			await this.loadUserTags();
		}
	};

	updateTag = async (tag) => {
		if (!tag) return;

		let updateTag = { ...tag, status: 3 };
		const tags = await fetch.POSTJSON('saveNFTAssetTag', updateTag);
		if (tags.ok) await this.loadUserTags();
	};

	lockAsset = async (ID?, systemLock?) => {
		const _accountInformation = get(accountInformation);
        const _Assets = get(Assets);

        let IDarray = [];
        if (ID) {
            if (Array.isArray(ID)) {
                IDarray = [...ID];
            } else {
                IDarray = [ID];
            }
        } else {
            let selectedAssets = await this.getBulkAssets();
            IDarray = selectedAssets.map(i => i.id);
        }
        
        let assets: any = _Assets.filter(i => IDarray.includes(i.id));

        if (assets.length) {
            for (let asset of assets) {
                if (asset.lock.LockBy) {
                    asset.lock.LockBy = null;
                    asset.lock["status"] = 4;
                } else {
                    asset.lock["LockBy"] = {};
                    asset.lock["LockBy"]["ID"] = _accountInformation.uid;
                    asset.lock["status"] = 3;
                }
                if (systemLock) {
                    asset.lock["systemLock"] = true;
                } else {
                    if (asset.lock["systemLock"] !== undefined) {
                        delete asset.lock["systemLock"];
                    } else {
                        asset.lock["systemLock"] = undefined;
                    }
                }
            }
    
            const response = await fetch.POSTJSONSILENT('saveNFTAsset', { assets: assets });
            if (response.ok) {
                let res = await response.json();
                if (res && res.assets) {
                    // UPDATE VERSIONS ON EXISTING EDITING ASSETS
                    let updateData = [];
                    let assetIDs = [];
                    for (let updatedAsset of res.assets) {
                        updateData.push({ lock: updatedAsset.lock, id: updatedAsset.id });
                        assetIDs.push(updatedAsset.id);
                    }
                    
                    if (updateData.length) {
                        let _Assets = get(Assets);
                        
                        for (let newData of updateData) {
                            let matchAsset = _Assets[_Assets.findIndex(i => i.id == newData.id)];
                            if (matchAsset) {
                                matchAsset.lock = newData.lock;
                            }
                        }
                        updateStore.store = Assets;
                        updateStore.value = _Assets;
                        updateStore.update();
                    }
                }
            }
        }
	};

	getOwners = (nfts, assets, assetIndex) => {
		let ownersArray = [];
		let nftOwners: any = nfts.filter((nft) => nft.id == assets[assetIndex].nftID);
        assets[assetIndex].owners = [];
        assets[assetIndex].poolURL = "";
		if (nftOwners.length > 0 && nftOwners[0].owners && nftOwners[0].owners.length > 0) {
			assets[assetIndex].owners = nftOwners[0].owners;
            assets[assetIndex].poolURL = nftOwners[0].poolURL;
			ownersArray = assets[assetIndex].owners;
		}
		return ownersArray;
	};

	showDetails = async (index, id) => {
		const _MinersInterface = get(MinersInterface);
		const _Assets = get(Assets);
		const _NFTs = get(NFTs);

        _Assets[index].ui_active = !_Assets[index].ui_active;
        
		if (_Assets[index].ui_active) {
			_MinersInterface.ui.activeRows.push(id);
			_Assets[index].owners = this.getOwners(_NFTs, _Assets, index);
		} else {
			_MinersInterface.ui.activeRows = removeItemFromArray(_MinersInterface.ui.activeRows, id);
		}

		Assets.update((value) => (value = _Assets));

		multiUpdateStore.store = MinersInterface;
		multiUpdateStore.set = [
			// {object: "miners.data.assets", value: assets},
			{ object: 'ui.activeRows', value: _MinersInterface.ui.activeRows },
		];
		multiUpdateStore.update();

		this.handleActiveRowWidth();
    }
    
    isExpandAll = false
    expandAll = async () => {
        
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
		return;
		// clearTimeout(this.harwTmr);
		// this.harwTmr = setTimeout(
		// 	() => {
		// 		let grid = document.getElementById('workersGrid');
		// 		if (!grid) return;
		// 		let gridWidth = grid.clientWidth;
		// 		let tempTRs: any = grid.querySelectorAll('.g-r-active-temp-content');
		// 		for (let i of tempTRs) {
		// 			i.style.width = gridWidth + 'px';
		// 		}
		// 	},
		// 	resize ? 80 : 0
		// );
	};

	checkAllRows = (checked) => {
		const _MinersInterface = get(MinersInterface);
		let checkboxes: any = _MinersInterface.ui.checkedRows;
		let newArray = checkboxes.map((item) => Object.assign({ id: item['id'], checked: checked, lock:item["lock"] }));
		updateStore.store = MinersInterface;
		updateStore.object = 'ui';
		updateStore.key = 'checkedRows';
		updateStore.value = newArray;
		updateStore.update();
	};

	sortTags = async (IDs) => {
		let ids = IDs.length ? IDs : [];
		const response = await fetch.POSTJSON('SaveNFTAssetTagOrder', { IDs: ids });

		if (response.ok) {
			// await this.loadUserTags();
		}
	};

	showHistory = async (asset) => {
        const _MinersInterface = get(MinersInterface);
        const response = await fetch.POSTJSON('GetNFTAssetDetails', { assetID: asset.id });
        if (response.ok) {
            let res = await response.json();

            let tasks = [];
            let tickets = [];
            if (res.tasks && res.tasks.length) {
                tasks = res.tasks.filter(i => i.platform == 1);
                tickets = res.tasks.filter(i => i.platform != 1);
            }

            multiUpdateStore.store = MinersInterface;
            multiUpdateStore.set = [
                { object: 'miners.history.open', value: true },
                { object: 'miners.history.data', value: res.history },
                { object: 'miners.history.tasks', value: tasks },
                { object: 'miners.history.tickets', value: tickets },
            ];
            multiUpdateStore.update();
        }
        
    };
    
    uploadCSV = async () => {

        setTimeout(async () => {
            const _MinersInterface = get(MinersInterface);
            for (let file of _MinersInterface.csv.files) {
                await Papa.parse(file, {
                    delimiter: "",
                    complete: async function (results) {
                        let columns = results.data[0];
                        let rows = results.data.slice(1);
                        const response = await fetch.POSTJSON('saveNFTAssetBulk', { columns, rows });
                        
                        if (response.ok) {
                            let res = await response.json();
                            res.matchNotFound = res.matchNotFound ? res.matchNotFound.filter(i => i != "") : undefined;

                            if (res && res.errors && res.errors.length) {
                                modal.modalType = 'error';
                                modal.modalTitle = 'Error Processing';
                                modal.modalText = res.errors.map(i => i.Value).join(", ");
                                modal.modalOpen = true;
                                modal.create();
                            } else {
                                modal.modalType = 'success';
                                modal.modalTitle = 'CSV Processed Successfully';
                                modal.modalText = res.matchNotFound ? "The following serial numbers were not found or updated: "+ res.matchNotFound.join(", ") : undefined;
                                modal.modalOpen = true;
                                modal.create();

                                let miners = new Miners
                                miners.loadAssets(true);
                            }                         

                        }
                    

                    }
                });
            }

        }, 0)
    }

    viewAsana = async (asset?) => {
        const _MinersInterface = get(MinersInterface);
        const response = await fetch.POSTJSON('getAsanaProjectData', {});
        let projects = [];
        if (response.ok) {
            let res = await response.json();
            
            if (res && res.length) {
                for (let department of res) {
                    for (let project of department.projects) {
                        project.name = project.name + ` (${department.name})`;
                        projects.push({ name: project.name, id: project.id });
                    }
                }
            }
            
            if (asset != undefined) {
                _MinersInterface.asana.apiParameters.assetIDs = [asset.id];
            } else {
                let selectedAssets:Array<object> = await this.getBulkAssets();
                if (selectedAssets.length) {
                    _MinersInterface.asana.apiParameters.assetIDs = selectedAssets.map(i => i["id"]);
                }
            }

            multiUpdateStore.store = MinersInterface;
            multiUpdateStore.set = [
                { object: "asana.open", value: true},
                { object: "asana.data", value: res },
                { object: "asana.projects", value: projects}
            ];
            multiUpdateStore.update();
        }
    }

    prepareAsanaProject = async (projectID) => {
        const _MinersInterface = get(MinersInterface);
        let fields = [];
        let departmentID = 0;
        let departmentUsers = [];
        for (let d of _MinersInterface.asana.data) {
            projectLoop: for (let project of d["projects"]) {
                
                if (project["id"] == projectID) {
                    fields = project["fields"];
                    departmentID = d["id"];
                    break projectLoop;
                }
            }
            if (departmentID) {
                departmentUsers = d["users"];
                break
            }
        }

        if (fields.length) {
            multiUpdateStore.store = MinersInterface;
            multiUpdateStore.set = [
                {object: "asana.apiParameters.departmentID", value:departmentID},
                {object: "asana.fields", value: fields},
                { object: "asana.departmentUsers", value: departmentUsers },
                {object: "asana.dataReady", value: departmentUsers.length ? true : false }
            ];
            multiUpdateStore.update();
        }
    }

    assignAsana = async (ids?: Array<number>) => {
        const _MinersInterface = get(MinersInterface);
        let fields = [];
        for (let field of _MinersInterface.asana.fields) {
            fields.push({ id: field.id, value: field["_selectedValue"] });
        }
        if (ids && ids.length) {
            _MinersInterface.asana.apiParameters.assetIDs = ids;
        }
        
        let passObj = { ..._MinersInterface.asana.apiParameters, fields }

        const response = await fetch.POSTJSON('saveAsanaTask', passObj);
        if (response.ok) {
            let res = await response.json();

            let task = res.tasks && res.tasks.length ? res.tasks[0] : undefined;

            this.loadAssets(true);

            modal.modalType = 'success';
            modal.modalTitle = 'Asana task assigned';
            if (task) {
                modal.modalText = "Asana Task ID: " + task.id
                modal.modalHTML = `<a href='${task.url}' class='dt AlignCenter btn btn-default mt-3 round btn-sm' target='_blank'>Open Asana</a>`;
            }
            modal.modalOpen = true;
            modal.modalOnClose = () => {
                multiUpdateStore.store = MinersInterface;
                multiUpdateStore.set = [
                    {object: "asana.open", value: false},
                ];
                multiUpdateStore.update();
            }
			modal.create();
        }
    }

    consideredLockIDs = [];
    considerLocking = async (id?) => {
        let ids = [];
        if (!id) {
            let selectedAssets = await this.getBulkAssets();
            selectedAssets = selectedAssets.filter(i => !i.lock.LockBy);
            ids = selectedAssets.map(i => i.id);
        } else {
            let _Assets = get(Assets);
            let selectedAsset = _Assets.filter(i=>i.id == id)
            if (selectedAsset.length  && !selectedAsset[0].lock.LockBy) {
                ids = [id];
            }
        }

        if (ids.length) {
            await this.lockAsset(ids, true);
            this.consideredLockIDs = ids;
        }
    }

    considerUnlocking = async () => {
        let _MinersInterface = get(MinersInterface);
        let ids = [];
        if (_MinersInterface.miners.edit.bulk) {
            let selectedAssets = await this.getBulkAssets();
            ids = selectedAssets.map(i => i.id);
        } else if (_MinersInterface.miners.edit.data && _MinersInterface.miners.edit.data.id) {
            ids = [_MinersInterface.miners.edit.data.id];
        }
        ids = ids.filter(i => this.consideredLockIDs.includes(i));

        if (ids) {
            await this.lockAsset(ids, true);
            this.consideredLockIDs = [];
        }
    }

    exportAssets = async (type) => {
        const _MinersInterface = get(MinersInterface);
        let selectedAssets = _MinersInterface.ui.checkedRows.filter(a => a.checked === true);
        let selectedAssetsIDs = Array.from(selectedAssets, i => i.id);

        const response = await fetch.POSTJSON('ExportNFTAssets', {assetIDs: [...selectedAssetsIDs] ,responseType: type});
        if (response.ok) { 
            let res = await response.json();
            // console.log(res);

            if (type == 2) {
                generatePDFfromBlob(res, "Assets");
            } else if (type == 3) {
                generateCSVFile(res);
            } else if (type == 4) {
                generateCSVFile(res);
            } else if (type == 5) {
                generateExcelFile(res, "Assets");
            }
        }
    }

    changeOwner = async (asset?) => {
        const _MinersInterface = get(MinersInterface);
        const response = await fetch.POSTJSON('getNFTClients', {});
        if (asset) {
            _MinersInterface.miners.owner.affectedAssets = [asset]
        } else {
            let selectedAssets = _MinersInterface.ui.checkedRows.filter(a => a.checked === true);
            _MinersInterface.miners.owner.affectedAssets = selectedAssets;
        }
        if (response.ok) {
            let res = await response.json();
            multiUpdateStore.store = MinersInterface;
            multiUpdateStore.set = [
                {object: "miners.owner.listOfAllCustomers", value: res},
                {object: "miners.owner.customerID", value: undefined},
                {object: "miners.owner.nftID", value: undefined},
                {object: "miners.owner.edit", value: true},
            ];
            multiUpdateStore.update();
        }
    }

    saveOwner = async (confirmed=false) => {
        const _MinersInterface = get(MinersInterface);
        const _Assets = get(Assets);
        const _NFTs = get(NFTs);
        let affectedAssets = _MinersInterface.miners.owner.affectedAssets;
        let assetIDs = affectedAssets.map(i => i.id);
        let assetsNFTIDs = affectedAssets.map(i => i.nftID);
        assetsNFTIDs = [...new Set(assetsNFTIDs)];
        let newOwnerNFTID = _MinersInterface.miners.owner.nftID;
        let newOwnerLocation = _NFTs.find(i => i.id == newOwnerNFTID);
        let newOwnerLocationID = 0;
        if (newOwnerLocation) {
            newOwnerLocationID = newOwnerLocation.location.id;
        }
        let locationMismatch = false;
        let findNFTs = _NFTs.filter(i => assetsNFTIDs.includes(i.id));
        for (let n of findNFTs) {
            if (n.location && n.location.id != newOwnerLocationID) {
                locationMismatch = true;
                break;
            }
        }
        
        if (confirmed || !locationMismatch) {
            const response = await fetch.POSTJSON('saveNFTClient', { assetIDs: assetIDs, customerID: _MinersInterface.miners.owner.customerID, nftID: newOwnerNFTID });
            if (response.ok) {
                modal.modalType = 'success';
                modal.modalTitle = 'Asset Moved to a New Owner';
                modal.modalHTML = `<span class="nowrap">Asset was moved to new customer ID: ${_MinersInterface.miners.owner.customerID}, NFT ID: ${_MinersInterface.miners.owner.nftID}</span>`
                modal.modalProps = { width: 550, actionText: "Close" }
                modal.modalOpen = true;
                modal.modalOnClose = () => {
                    multiUpdateStore.store = MinersInterface;
                    multiUpdateStore.set = [
                        { object: "miners.owner.edit", value: false },
                    ];
                    multiUpdateStore.update();
                    this.loadAssets(true);
                }
                modal.create();
            }
        } else {
            modal.modalType = "Warning";
            modal.modalOpen = true
            modal.modalTitle = "Locations Warning"
            modal.modalText = `Miners locations mismatch was detected while trying to move ownership. Please confirm to proceed with the moving process.`
            modal.modalOnSubmit = () => this.saveOwner(true);
            modal.modalCloseOnSubmit = true;
            modal.modalProps = { width: 450, actionText: "Confirm" }
            modal.create();
        }
    }

    showStats = async (asset?) => {
        const _MinersInterface = get(MinersInterface);
        let assetIDs = [];
        if (asset) {
            assetIDs.push(asset.id);
        } else {
            let selectedAssets = await this.getBulkAssets();
            assetIDs = selectedAssets.map(i => i.id);
            if (!assetIDs.length) {
                assetIDs = _MinersInterface.miners.stats.assetIDs;
            }
        }
        const response = await fetch.POSTJSON('getNFTStatsByGroup', { type: _MinersInterface.miners.stats.type, assetIDs });
        if (response.ok) {
            let res = await response.json();
            multiUpdateStore.store = MinersInterface;
            multiUpdateStore.set = [
                { object: "miners.stats.open", value: true},
                { object: "miners.stats.data", value: res},
                { object: "miners.stats.assetIDs", value: assetIDs},
            ];
            multiUpdateStore.update();
        }
        
    }
}



const CreditsMethods = {
	ui: {
        issueNewCredit: false,
        listOfCustomers: [],
        listOfCoins : [],
        openAuth: false,
        transactionGrid: []
    },
    credit: {
        authentication: {},
        coinCode: "",
        coinCodeDisplay: "",
        amountMasked: 0,
        amount: 0,
        reason: "",
        toCustomerID:0
    },
    transactions: {
        accountID: 0,
        fromDate: undefined,
        toDate: undefined,
        qboSyncStatus: -1
    }
};


export const CreditsInterface = writable(clone(CreditsMethods));

export class Credits {

    loadCredits = async () => {
        let _CreditsInterface = get(CreditsInterface);
        let _accountsIncludingSub = get(accounts);
        let creditCoins = _accountsIncludingSub.filter(i => i.isCreditAccount);
        // let accountID = creditCoins.length ? creditCoins[0].id : 0;
        if (creditCoins.length) {
            const response = await fetch.POSTJSON('GetTransactions', { ..._CreditsInterface.transactions, credits:true });
            if (response.ok) {
                let res = await response.json();
                updateStore.store = CreditsInterface;
                updateStore.object = "ui.transactionGrid";
                updateStore.value = res;
                updateStore.update();
            }
        }
    }

    issueNewCredit = async () => {
        let _CreditsInterface = get(CreditsInterface);
        let _allTokens = get(allTokens);
        let creditCoin = _allTokens.filter(i => i.isCredit);
        if (creditCoin.length) creditCoin.map(i => i.coinCode);
        const customers = await this.getCustomers();

        _CreditsInterface.ui.listOfCoins = creditCoin;
        _CreditsInterface.ui.listOfCustomers = customers;
        _CreditsInterface.ui.issueNewCredit = true;
        multiUpdateStore.store = CreditsInterface;
        multiUpdateStore.set = [
            { object: "ui", value: _CreditsInterface.ui }
        ];
        multiUpdateStore.update();
    }

    createCredit = async (authed) => {
        let _CreditsInterface = get(CreditsInterface);
        if (!authed) {
            _CreditsInterface.credit.authentication = {};
        }
        const response = await fetch.POSTJSON('createCredit', _CreditsInterface.credit);
        if (response.ok) {
            let res = await response.json();
            let success = false;
            
            if (res && res.authentication && res.authentication.success) {
                success = true;
            } else {
                success = false;
            }

            if (authed && success) {
                let customer = _CreditsInterface.ui.listOfCustomers.filter(i => i.id == _CreditsInterface.credit.toCustomerID);
                let customerName = customer.length ? customer[0].tag : `ID: ${_CreditsInterface.credit.toCustomerID}`;
                modal.modalType = 'Success';
                modal.modalOpen = true;
                modal.modalTitle = 'Credit Issued';
                modal.modalHTML = `Credit of <b>${_CreditsInterface.credit.amount} ${_CreditsInterface.credit.coinCodeDisplay}</b> was issued to <b>${customerName}</b>.`;
                modal.modalOnClose = () => {
                    multiUpdateStore.store = CreditsInterface;
                    multiUpdateStore.set = [
                        { object: "ui.issueNewCredit", value: false }
                    ];
                    multiUpdateStore.update();
                }
                modal.create();
                await this.loadCredits();
            } else if (!success) {
                multiUpdateStore.store = CreditsInterface;
                multiUpdateStore.set = [
                    { object: "credit.authentication", value: res.authentication },
                    { object: "ui.openAuth", value: true }
                ];
                multiUpdateStore.update();
            }
        }
    }

    getCustomers = async () => {
        const response = await fetch.POSTJSON('getCustomersForCredit', {});
        if (response.ok) {
            let res = await response.json();
            return res;
        }
    }

}



const DashboardMethods= {
	ui: {
        somehting: false,
    },
    getNFTLocations: {
        payLoad: {
            powerType: undefined,
            State: undefined,
            Country: undefined
        },
        response: undefined,
        selectedLocation: undefined
    },
    getNFTLocationHeatmap: {
        payLoad: {
            locationID: undefined,
            fromDt: undefined,
            toDt: undefined,
            reportID: 1 // 1-hashrate / 2-uptime / 3-interruptions / 4-tickets
        },
        response: undefined
    }
};

export const powerType = (type:number) => {
    let obj = {
        0: "None",
        1: "Grid",
        2: "Coal",
        3: "Gas",
        4: "Hydro",
        5: "Solar",
    }
    return obj[type]
}
/*
   Public Enum ePowerType
        None = 0
        Grid = 1
        Coal = 2
        Gas = 3
        Hydro = 4
        Solar = 5
    End Enum
*/


export const DashboardInterface = writable(clone(DashboardMethods));

export class Dashboard {

    getStats = async () => {
        await this.getNFTLocations();
        await this.getNFTLocationHeatmap();
    }

    getNFTLocations = async () => {
        const _DashboardInterface = get(DashboardInterface);
        const response = await fetch.POSTJSON('getNFTLocations', {});
        let res;
        if (response.ok) {
            res = await response.json();
            if (res && res.length) {
                if (_DashboardInterface.getNFTLocationHeatmap.payLoad.locationID) {
                    _DashboardInterface.getNFTLocations.selectedLocation = res.filter(i => i.id === _DashboardInterface.getNFTLocationHeatmap.payLoad.locationID);
                    if (_DashboardInterface.getNFTLocations.selectedLocation.length) {
                        _DashboardInterface.getNFTLocations.selectedLocation = _DashboardInterface.getNFTLocations.selectedLocation[0];
                    }
                } else {
                    _DashboardInterface.getNFTLocations.selectedLocation = res[0];
                }
            }
            multiUpdateStore.store = DashboardInterface;
            multiUpdateStore.set = [
                { object: "getNFTLocations.response", value: res},
                { object: "getNFTLocationHeatmap.response", value: undefined},
                { object: "getNFTLocations.selectedLocation", value: _DashboardInterface.getNFTLocations.selectedLocation},
            ];
            multiUpdateStore.update();
        }
        return res;
    }

    getNFTLocationHeatmap = async (locationID?) => {
        const _DashboardInterface = get(DashboardInterface);
        const response = await fetch.POSTJSON('getNFTLocationHeatmap', _DashboardInterface.getNFTLocationHeatmap.payLoad);
        _DashboardInterface.getNFTLocationHeatmap.response = undefined;

        let resParsed = [];
        if (response.ok) {
            let res = await response.json();

            for (let pod of res) {
                for (let isle of pod.data) {
                    let shelfDict = {}
                    let allBinNames = []
                    let allShelfNames = []
                    for (let shelf of isle.data) {
                        let binDict = {}
                        for (let bin of shelf.data) {
                            binDict[bin.name] = bin;
                            let nB = Number(bin.name);
                            if (!allBinNames.includes(nB))
                            allBinNames.push(nB)
                        }
                        shelf["data"] = binDict;
                        let nS = Number(shelf.name);
                        if (!allShelfNames.includes(nS)) {
                            allShelfNames.push(nS)
                        }
                        // shelf["allBinNames"] = allBinNames
                        shelfDict[shelf.name] = shelf["data"];
                    }
                    isle["data"] = shelfDict;
                    isle["allBinNames"] = allBinNames;
                    isle["allShelfNames"] = allShelfNames;
                }
                resParsed.push(pod)
            }
            res = resParsed;
            // console.log(res);
            updateStore.store = DashboardInterface;
            updateStore.object = "getNFTLocationHeatmap.response"
            updateStore.value = res;
            updateStore.update();
        }
    }

}