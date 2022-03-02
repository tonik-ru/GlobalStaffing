import { Selectors } from './general';
import { Unformat } from './format';
import { Regex } from "./regex";

export function Validate(parent) {
    let valid = true;
    let parentWrap = document.getElementById(parent);
    if (!parentWrap) parentWrap = document.querySelector("." + parent);
    if (parentWrap) {
        let s = Selectors;
        let sObj = Object.values(s);
        for (let element of sObj) {
            let elements = parentWrap.querySelectorAll(element);
            for (let el of elements) {
                if (!el["ariaRequired"]) continue;
                let elParent = el.parentElement;
                let elParentClass;
                
                if (elParent) {
                    elParentClass = elParent.classList;
                    
                    if (elParentClass.contains("bbInput") && !el["ariaDisabled"]) { // INPUT
                        if (el["value"] == "") {
                            el.classList.add("error");
                            valid = false;
                            continue;
                        }
                        if (el["value"] != "" && el["type"] == "email") { // EMAIL
                            if (!Regex.Email().test(el["value"])) {
                                el.classList.add("error");
                                valid = false;
                                continue;
                            }
                        } else if (el["value"] != "" && el["type"] == "password" && el["ariaRequired"] != "silent") { // PASSWORD
                            if (!Regex.Password().test(el["value"])) {
                                el.classList.add("error");
                                valid = false;
                                continue;
                            }
                            let pFields = parentWrap.querySelectorAll("[type='password']");
                            if (pFields.length > 1) { // CONFIRM PASSWORD INPUT + PASSWORD FIELD
                                if (pFields[0]["value"] && pFields[1]["value"] && pFields[0]["value"] != pFields[1]["value"]) {
                                    pFields[1].classList.add("error");
                                    valid = false;
                                    continue;
                                }
                            }
                        } else if (el["value"] != "" && (el["ariaValueMax"] || el["ariaValueMin"]) && el["ariaCurrent"] == "date") { // DATE
                            let valueDate = Unformat.Date(el["value"]);
                            let mDate = Unformat.Date(el["ariaValueMax"]);
                            if (el["ariaValueMax"]) {
                                if (valueDate > mDate) {
                                    el.classList.add("error");
                                    valid = false;
                                    continue;
                                }
                            } else {
                                if (valueDate < mDate) {
                                    el.classList.add("error");
                                    valid = false;
                                    continue;
                                }
                            }
                        }
                    } else if (elParentClass.contains("bbTextArea") && !el["ariaDisabled"]) { // TEXTAREA
                        if (!el["value"]) {
                            el.classList.add("error");
                            valid = false;
                            continue;
                        }
                    } else if (elParentClass.contains("bbDD") && !el["ariaDisabled"]) { // DROPDOWN
                        if (!el["ariaSelected"] || el["ariaSelected"] == "false") {
                            el.classList.add("error");
                            valid = false;
                            continue;
                        }
                    } else if (el.classList.contains("bbToggle") && !el["ariaDisabled"]) { // TOGGLE
                        if (!el["ariaChecked"] || el["ariaChecked"] == "false") {
                            el.classList.add("error");
                            valid = false;
                            continue;
                        }
                    } else if (el.classList.contains("bbToggleGroup") && !el["ariaDisabled"]) { // TOGGLE GROUP
                         if (!el["ariaChecked"] || el["ariaChecked"] == "false") {
                            el.classList.add("error");
                            valid = false;
                            continue;
                        }
                        
                    } else if (el.classList.contains("bbCB") && !el["ariaDisabled"]) { // CHECKBOX
                        if (!el["ariaChecked"] || el["ariaChecked"] == "false") {
                            el.classList.add("error");
                            valid = false;
                            continue;
                        }
                    } else if (el.classList.contains("bbCustomValidator") && (!el["ariaDisabled"] || el["ariaDisabled"] == "false")) { // CUSTOM VALIDATOR
                        if (!el["ariaSelected"] || el["ariaSelected"] == "false") {
                            el.classList.add("error");
                            el.nextElementSibling.classList.add("error");
                            valid = false;
                            continue;
                        }
                    }

                }          
            }

        }
        if (!valid) {
            let firstElement:any = parentWrap.querySelectorAll(".error");
            if (firstElement[0]) {
                firstElement[0].scrollIntoView({behavior: 'smooth'});
            } else {
                parentWrap.scrollIntoView({behavior: 'smooth'});
            }
        }
    }
    return valid;
}