/** The value a chip stands for, usually the id of an entity. */
export type ChipValue = string | number;

export class Chip {
    tag: string;
    displayText: string;
    value?: ChipValue;
    deleted?: boolean;
    inactive?: boolean;

    constructor(tag: string, displayText: string, value?: ChipValue, deleted = false, inactive = false) {
        this.tag = tag;
        this.displayText = displayText;
        this.value = value;
        this.deleted = deleted;
        this.inactive = inactive;
    }

    static findByTag(tag: string) {
        return (chip: Chip) => chip.tag.toLocaleUpperCase() === tag.toLocaleUpperCase();
    }

    static findByValue(value: ChipValue) {
        return (chip: Chip) => chip.value?.toString().toLocaleUpperCase() === value.toString().toLocaleUpperCase();
    }

    static fromOption({id, code, name}: {id: number; code: string; name: string}) {
        return new Chip(code, `${code} - ${name}`, id);
    }
}
