import { ChevronDown } from "lucide-react";
import FormField from "./FormField";

export default function SelectField({
  options = [],
  placeholder = "اختر من القائمة",
  placeholderDisabled = true,
  wrapValue = false,
  ...props
}) {
  const selectedLabel = options.find((option) => option.value === props.value)?.label ?? placeholder;
  const wrapControl = wrapValue ? (control) => (
    <div className="zumrah-select-wrap">
      {control}
      <span className="zumrah-select-wrap__value" aria-hidden="true">
        <span>{selectedLabel}</span>
        <ChevronDown size={16} strokeWidth={1.75} />
      </span>
    </div>
  ) : undefined;

  return (
    <FormField {...props} as="select" wrapControl={wrapControl}>
      <option value="" disabled={placeholderDisabled}>{placeholder}</option>
      {options.map((option) => (
        <option key={option.value} value={option.value}>{option.label}</option>
      ))}
    </FormField>
  );
}
