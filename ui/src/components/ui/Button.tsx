import type { ButtonHTMLAttributes, ReactNode } from 'react';
import { Icon, type IconName } from './Icon.tsx';

type ButtonProps = Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'type'> & {
  variant?: 'primary' | 'secondary' | 'text' | 'danger';
  size?: 'small' | 'medium';
  icon?: IconName;
  children?: ReactNode;
};

export function Button({ variant = 'secondary', size = 'medium', icon, children, className = '', ...rest }: ButtonProps) {
  return (
    <button className={`btn ${className}`} data-size={size} data-variant={variant} type="button" {...rest}>
      {icon && <Icon name={icon} size={size === 'small' ? 14 : 16} />}
      {children}
    </button>
  );
}

export function IconButton({ icon, label, size = 'medium', className = '', ...rest }: Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'type'> & { icon: IconName; label: string; size?: 'small' | 'medium' }) {
  return (
    <button aria-label={label} className={`icon-btn ${className}`} data-size={size} title={label} type="button" {...rest}>
      <Icon name={icon} size={size === 'small' ? 16 : 18} />
    </button>
  );
}
