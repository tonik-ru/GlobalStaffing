export class Regex {
	static Email() {
		return /^(([^<>()[\]\\.,;:\s@\"]+(\.[^<>()[\]\\.,;:\s@\"]+)*)|(\".+\"))@((\[[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\])|(([a-zA-Z\-0-9]+\.)+[a-zA-Z]{2,}))$/g;
	}
	static Password() {
		//must contain at least eight characters, at least one number and both lower and uppercase letters and special characters
		return /^(?=.*\d)(?=.*[a-z])(?=.*[A-Z])(?=.*[a-zA-Z]).{8,}$/g;
	}
	static Pin() {
		//must contain at least 4 characters and only numbers
		return /^[0-9]{4,6}$/;
	}
	static Space() {
		return /\s/g;
	}
	static Zip() {
		//can contains Letters, numbers
		return /^[/a-zA-Z0-9 -]+$/g;
	}
	static Phone() {
		return /^\+?[0-9-()+ ]+$/g;
	}
	static LettersNumbers() {
		return /^[a-zA-Z0-9 ]+$/g;
    }
    static phoneFullSplit() {
        return /(9[976]\d|8[987530]\d|6[987]\d|5[90]\d|42\d|3[875]\d|2[98654321]\d|9[8543210]|8[6421]|6[6543210]|5[87654321]|4[987654310]|3[9643210]|2[70]|7|1)\d{1,14}$/g;
    }
}
